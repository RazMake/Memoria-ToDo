import { mkdir, mkdtemp, readFile, rm, stat, writeFile } from 'node:fs/promises';
import { randomUUID } from 'node:crypto';
import { tmpdir } from 'node:os';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { emulatorSupport as realEmulatorSupport, withEmulator as realWithEmulator } from './android-emulator.mjs';
import { createCommands as realCreateCommands, messageOf } from './github-runs.mjs';
import { escapePattern } from './regular-expression.mjs';
import { withCleanup } from './with-cleanup.mjs';

export function deviceConfiguration(config) {
  if (!config?.sdk?.version) throw new Error('The repository has no SDK pin.');
  return { ...config, sdk: { ...config.sdk }, test: { ...config.test, runner: 'VSTest' } };
}

export function deviceFilter(kinds, namespaces, filter) {
  const value = name => {
    const found = new RegExp(`${name} = "([^"]+)"`).exec(kinds)?.[1];
    if (!found) throw new Error(`The test kind ${name} is missing.`);
    return found;
  };
  const trait = value('TraitName');
  const selectedKinds = `(${trait}=${value('UxKind')}|${trait}=${value('IntegrationKind')})`;
  if (filter) return filter;
  if (namespaces.some(name => !/^[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*$/.test(name))) throw new Error('A device namespace is invalid.');
  return namespaces.length ? `${selectedKinds}&(${namespaces.map(name => `FullyQualifiedName~${name}.`).join('|')})` : selectedKinds;
}

export function validateResults(result, exitCode) {
  const counts = ['total', 'executed', 'passed', 'failed', 'notExecuted', 'resultCount', 'passedResultCount'];
  if (!result || counts.some(key => !Number.isSafeInteger(result[key]) || result[key] < 0)) throw new Error('The device test report is missing or invalid.');
  if (exitCode !== 0 || result.total === 0 || result.total !== result.executed || result.total !== result.passed
    || result.failed !== 0 || result.notExecuted !== 0 || result.resultCount !== result.total
    || result.passedResultCount !== result.total || !['Completed', 'Passed'].includes(result.outcome)) {
    throw new Error(`Device tests did not all pass: ${JSON.stringify(result)}, process exit ${exitCode}.`);
  }
}

function adbPath(properties, selectedSdk) {
  const sdk = properties.find(value => value.startsWith('-p:AndroidSdkDirectory='))?.slice('-p:AndroidSdkDirectory='.length) || selectedSdk;
  return sdk ? join(sdk, 'platform-tools', process.platform === 'win32' ? 'adb.exe' : 'adb') : 'adb';
}

async function androidProject(execute, project, properties, extra = []) {
  const selected = JSON.parse(await execute('dotnet', ['msbuild', project, ...properties,
    `-getProperty:${['TargetFramework', 'ApplicationId', 'AndroidSdkDirectory', ...extra].join(',')}`])).Properties;
  if (!/^net\d+\.\d+-android$/.test(selected?.TargetFramework)) throw new Error(`The project ${project} selected ${selected?.TargetFramework}, not Android.`);
  if (!/^[a-zA-Z]\w*(?:\.[a-zA-Z]\w*)+$/.test(selected.ApplicationId)) throw new Error(`The project ${project} has no valid ApplicationId.`);
  return selected;
}

const activityClass = (id, name) => name.startsWith('.') ? `${id}${name}` : name;
const resumedActivity = output => output.split(/\r?\n/).find(line => /^\s*ResumedActivity:/.test(line));

export async function checkAppStartup({ project, device, properties, execute, build = execute, log }) {
  log(`Reading the real Android app's build settings: ${project}`);
  const selected = await androidProject(execute, project, properties);
  const id = selected.ApplicationId;
  const adb = args => execute(adbPath(properties, selected.AndroidSdkDirectory), ['-s', device, 'shell', ...args]);
  log(`Building and installing the real app ${id} on ${device}`);
  await build('dotnet', ['build', project, ...properties, '-f', selected.TargetFramework, '-c', 'Debug',
    '-r', 'android-x64', '-p:EmbedAssembliesIntoApk=true', `-p:AdbTarget=-s ${device}`, '-t:Install'], { live: true });

  log(`Clearing only ${id} on the owned emulator ${device}`);
  const cleared = await adb(['pm', 'clear', id]);
  if (cleared.trim() !== 'Success') throw new Error(`Clearing ${id} failed: ${cleared.trim()}`);
  log(`Resolving the installed launcher for ${id}`);
  const resolved = await adb(['cmd', 'package', 'resolve-activity', '--brief',
    '-a', 'android.intent.action.MAIN', '-c', 'android.intent.category.LAUNCHER', '-p', id]);
  const component = resolved.split(/\r?\n/).map(line => line.trim())
    .find(line => line.startsWith(`${id}/`) && /^[\w.$]+$/.test(line.slice(id.length + 1)));
  if (!component) throw new Error(`No launcher resolved for ${id}: ${resolved.trim()}`);

  log(`Starting the real app through ${component}`);
  const launch = await adb(['am', 'start', '-W', '-a', 'android.intent.action.MAIN',
    '-c', 'android.intent.category.LAUNCHER', '-n', component]);
  if (!/^Status:\s*ok\s*$/m.test(launch) || /^\s*(?:Error|Warning|Exception|Failure)\b/im.test(launch)) {
    throw new Error(`The real app ${id} did not launch successfully: ${launch.trim()}`);
  }
  const entry = activityClass(id, component.slice(id.length + 1));
  const eventTag = 'wm_on_top_resumed_gained_called';
  const filters = [`${eventTag}:I`, "'*:S'"];
  const processIdPattern = /^[1-9]\d*$/;
  const processId = async () => (await adb(['pidof', id])).trim();
  let pid;
  let step = 'checking the launched process';
  try {
    log(`Checking the launched process for ${id}`);
    pid = await processId();
    if (!processIdPattern.test(pid)) {
      throw new Error(`The real app ${id} must have exactly one running process after launch: ${pid || 'no process'}.`);
    }
    step = 'waiting for the destination screen';
    log(`Waiting for a foreground screen other than ${entry} in ${id}, process ${pid}`);
    const payload = `\\[\\d+,((?!${escapePattern(entry)},)[\\w.$]+),[^\\]\\r\\n]+\\]`;
    const event = await adb(['logcat', '-b', 'events', `--pid=${pid}`, '-m', '1', '-e', `'${payload}'`, ...filters]);
    const screen = new RegExp(`${eventTag}\\s*:\\s*${payload}\\s*$`, 'm').exec(event)?.[1];
    if (!screen || screen === entry) throw new Error(`No destination screen event for ${id}: ${event.trim() || 'no event'}`);

    step = 'checking the process and foreground screen after the destination event';
    log(`Android reported ${screen} in front; checking the process and foreground screen for ${id}`);
    if (await processId() !== pid) throw new Error(`The real app ${id} exited or restarted while opening its screen.`);
    const resumed = resumedActivity(await adb(['dumpsys', 'activity', 'activities']));
    const foreground = /\su\d+\s+([\w.]+)\/([\w.$]+)(?:\s|})/.exec(resumed ?? '');
    if (foreground?.[1] !== id || activityClass(id, foreground[2]) === entry) {
      throw new Error(`The real app ${id} has no destination screen in front: ${resumed?.trim() ?? 'no resumed activity'}`);
    }
  } catch (error) {
    const diagnostics = [];
    const collect = async (name, read) => {
      try {
        diagnostics.push(`${name}: ${await read()}`);
      } catch (diagnosticError) {
        diagnostics.push(`${name} diagnostic failed: ${messageOf(diagnosticError)}`);
      }
    };
    if (processIdPattern.test(pid ?? '')) {
      await collect('Screen events', async () => (await adb(['logcat', '-d', '-b', 'events', `--pid=${pid}`, ...filters])).trim() || 'no events');
    } else {
      diagnostics.push('Screen events unavailable: no single app process was found.');
    }
    await collect('Foreground screen', async () => resumedActivity(await adb(['dumpsys', 'activity', 'activities']))?.trim() ?? 'no resumed activity');
    throw new Error(`Android startup failed while ${step}: ${messageOf(error)} ${diagnostics.join(' ')}`, { cause: error });
  }
  log(`Real Android app startup passed: ${id}`);
}

function parseArguments(args) {
  const values = { namespaces: [] };
  const valued = { '--project': 'project', '--device': 'device', '--filter': 'filter', '--results-directory': 'resultsDirectory' };
  for (let i = 0; i < args.length; i++) {
    const name = args[i];
    if (name === '--emulator') {
      if (values.emulator) throw new Error('Invalid Android device test arguments.');
      values.emulator = true;
      continue;
    }
    const value = args[++i];
    if (!value || (name !== '--namespace' && !valued[name]) || (valued[name] && values[valued[name]])) throw new Error('Invalid Android device test arguments.');
    if (name === '--namespace') values.namespaces.push(value);
    else values[valued[name]] = value;
  }
  return values;
}

async function refuseExisting(directory) {
  try {
    await stat(directory);
  } catch (error) {
    if (error.code === 'ENOENT') return;
    throw error;
  }
  throw new Error(`The results directory ${directory} already exists; give a new one.`);
}

/** Runs the device tests, on the emulator when `--emulator` is given, otherwise on the device `--device` or `DEVICE` names. */
export async function main(args, {
  emulatorSupport = realEmulatorSupport, withEmulator = realWithEmulator, environment = process.env,
  createCommands = realCreateCommands,
} = {}) {
  const values = parseArguments(args);
  if (!values.project) throw new Error('--project is required.');
  const root = process.cwd();
  if (values.emulator) {
    if (values.device || environment.DEVICE) {
      throw new Error('--emulator runs the tests on its own emulator, so it cannot be combined with --device or the DEVICE environment variable.');
    }
    const support = await emulatorSupport();
    if (!support.available) throw new Error(`--emulator cannot run here. ${support.reason}`);
    const results = values.resultsDirectory ? resolve(values.resultsDirectory) : join(root, 'test-results', `android-${randomUUID()}`);
    await refuseExisting(results);
    // The emulator's script creates the results directory and saves the emulator's logs into it.
    return withEmulator(({ device }) => runDeviceTests(values, device, results, environment, true, createCommands), { resultsDirectory: results });
  }
  const device = values.device ?? environment.DEVICE;
  if (!device) throw new Error('Select an attached Android device with --device or DEVICE, or run on an emulator with --emulator.');
  await mkdir(join(root, 'test-results'), { recursive: true });
  const results = values.resultsDirectory ? resolve(values.resultsDirectory) : await mkdtemp(join(root, 'test-results', 'android-'));
  if (values.resultsDirectory) await mkdir(results);
  return runDeviceTests(values, device, results, environment, false, createCommands);
}

async function runDeviceTests(values, device, results, environment, onEmulator, createCommands) {
  const root = process.cwd();
  const project = resolve(values.project);
  const configuration = deviceConfiguration(JSON.parse(await readFile('global.json', 'utf8')));
  const props = await readFile('Directory.Build.props', 'utf8');
  const minutes = Number(/--hangdump-timeout (\d+)m/.exec(props)?.[1]);
  if (!Number.isSafeInteger(minutes) || minutes <= 0) throw new Error('The repository has no test hang bound.');
  const filter = deviceFilter(await readFile(join(root, 'tests', 'Testing', 'Kinds', 'TestKinds.cs'), 'utf8'),
    values.namespaces, values.filter);
  const directory = await mkdtemp(join(tmpdir(), 'memoria-device-runner-'));
  const execute = createCommands(directory);
  const properties = ['-p:MemoriaAndroidTestTarget=android'];
  if (environment.ANDROID_HOME) properties.push(`-p:AndroidSdkDirectory=${environment.ANDROID_HOME}`);
  if (environment.JAVA_HOME) properties.push(`-p:JavaSdkDirectory=${environment.JAVA_HOME}`);
  let applicationId;
  let adb;
  let started = false;
  await withCleanup(async () => {
    await writeFile(join(directory, 'global.json'), JSON.stringify(configuration));
    const selected = await androidProject(execute, project, properties, ['MemoriaIsTestProject']);
    const framework = selected.TargetFramework;
    if (selected.MemoriaIsTestProject !== 'true') throw new Error('The selected Android project is not a test host.');
    applicationId = selected.ApplicationId;
    adb = adbPath(properties, selected.AndroidSdkDirectory);
    const limited = (...args) => createCommands(directory, AbortSignal.timeout(minutes * 60_000))(...args);
    if (onEmulator) {
      const metadata = JSON.parse(await readFile(join(root, '.agents', 'release-platforms.json'), 'utf8'));
      const app = metadata.platforms?.android?.roots?.[0];
      if (typeof app !== 'string' || !app) throw new Error('The release metadata has no Android app project.');
      await checkAppStartup({
        project: resolve(root, app), device, properties, execute: limited, build: execute,
        log: line => process.stdout.write(`${line}\n`),
      });
    }
    process.stdout.write(`Building Android test host for ${framework}\n`);
    await execute('dotnet', ['build', project, ...properties, '-f', framework], { live: true });
    const report = join(results, 'test-results.trx');
    process.stdout.write(`Running ${filter} on ${device}, waiting up to ${minutes * 60} seconds for the test host's data\n`);
    started = true;
    await execute('dotnet', ['test', project, ...properties, '-f', framework, '--no-build',
      `-p:DeviceRunnersDevice=${device}`, `-p:DeviceRunnersDataTimeout=${minutes * 60}`, '--filter', filter, '--logger', 'trx', '--results-directory', results], { live: true });
    const counts = JSON.parse(await execute('pwsh', ['-NoProfile', '-File', join(root, '.agents', 'android-device-tests', 'read-trx.ps1'), report]));
    validateResults(counts, 0);
    process.stdout.write(`Android device tests passed: ${counts.passed}, skipped: ${counts.notExecuted}. Report: ${report}\n`);
  }, async () => {
    await withCleanup(async () => {
      if (started && !onEmulator) { // an emulator is stopped whole right after, so its test host needs no stop of its own
        process.stdout.write(`Stopping test host ${applicationId} on ${device}\n`);
        await execute(adb, ['-s', device, 'shell', 'am', 'force-stop', applicationId]);
      }
    }, () => rm(directory, { recursive: true, force: true }));
  });
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    await main(process.argv.slice(2));
  } catch (error) {
    process.stderr.write(`${messageOf(error)}\n`);
    process.exitCode = 1;
  }
}

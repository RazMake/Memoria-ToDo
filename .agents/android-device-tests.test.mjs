import assert from 'node:assert/strict';
import { describe, test } from 'node:test';
import { deviceConfiguration, deviceFilter, main, validateResults } from './android-device-tests.mjs';
import * as startup from './android-device-tests.mjs'; // a namespace, so a missing checkAppStartup fails its own tests, not the whole file
import { execFileSync } from 'node:child_process';
import { copyFileSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

describe('Android device test results (unit)', () => {
  const passing = { total: 3, executed: 3, passed: 3, failed: 0, notExecuted: 0, resultCount: 3, passedResultCount: 3, outcome: 'Completed' };
  test('accepts a complete passing report and successful process', () => {
    assert.doesNotThrow(() => validateResults(passing, 0));
  });

  for (const [reason, result, exit] of [
    ['no matching tests', { ...passing, total: 0, executed: 0, passed: 0, resultCount: 0, passedResultCount: 0 }, 0],
    ['a missing report', null, 0],
    ['a failed test', { ...passing, failed: 1, passed: 2, passedResultCount: 2 }, 1],
    ['a skipped test', { ...passing, executed: 2, passed: 2, notExecuted: 1, passedResultCount: 2 }, 0],
    ['missing individual results', { ...passing, resultCount: 2 }, 0],
    ['a failed process despite a passing report', passing, 1],
    ['an interrupted report', { ...passing, outcome: 'Aborted' }, 0],
  ]) {
    test(`rejects ${reason}`, () => assert.throws(() => validateResults(result, exit)));
  }
});

describe('Android device runner configuration (unit)', () => {
  test('isolates VSTest while retaining the repository SDK pin and roll-forward policy', () => {
    const original = { sdk: { version: '11.0.100', workloadVersion: '11.0.100.1', rollForward: 'latestPatch' }, test: { runner: 'Microsoft.Testing.Platform' } };
    const device = deviceConfiguration(original);
    assert.deepEqual(device.sdk, original.sdk);
    assert.equal(device.test.runner, 'VSTest');
    assert.equal(original.test.runner, 'Microsoft.Testing.Platform');
  });
  test('uses the test-kind source and limits native execution to selected modules', () => {
    const kinds = 'TraitName = "Kind"; UxKind = "Screen"; IntegrationKind = "Boundary";';
    assert.equal(deviceFilter(kinds, ['Example.Configure', 'Example.Tasks']), '(Kind=Screen|Kind=Boundary)&(FullyQualifiedName~Example.Configure.|FullyQualifiedName~Example.Tasks.)');
  });
  test('rejects a missing test-kind definition before running the device', () => {
    assert.throws(() => deviceFilter('', []), /test kind/i);
  });
});

// Contract: `export async function main(args, { emulatorSupport, withEmulator } = {})` rejects with the failure's message.
// With --emulator it asks emulatorSupport first, before any file is read or process started, and does everything else inside
// withEmulator(run, { resultsDirectory }), so the emulator is booted and stopped within the one command.
describe('Android device tests on a local emulator (unit)', () => {
  const project = 'tests/Android/Tests/Memoria.ToDo.Android.Tests.csproj';
  const unavailable = { available: false, reason: 'Windows Hypervisor Platform is off; turn it on with Enable-WindowsOptionalFeature.' };

  test('refuses --emulator at once, naming the feature and how to turn it on, when the machine cannot run the emulator', async () => {
    await assert.rejects(main(['--project', project, '--emulator'], {
      emulatorSupport: async () => unavailable,
      withEmulator: () => assert.fail('no emulator may start'),
    }), error => {
      assert.match(error.message, /Windows Hypervisor Platform/);
      assert.match(error.message, /Enable-WindowsOptionalFeature/);
      return true;
    });
  });

  // `environment` replaces process.env for DEVICE.
  for (const [how, args, environment] of [
    ['--device', ['--device', 'emulator-5556'], {}],
    ['the DEVICE environment variable', [], { DEVICE: 'emulator-5556' }],
  ]) {
    test(`refuses --emulator together with ${how}, naming the conflict, before asking the emulator or building`, async () => {
      await assert.rejects(main(['--project', project, '--emulator', ...args], {
        environment,
        emulatorSupport: async () => ({ available: true, reason: 'ok' }),
        withEmulator: () => assert.fail('no emulator may start'),
      }), /--emulator/);
    });
  }

});

// These reach the script's real check of the results folder (a `stat`), so each uses its own temporary folder.
describe('Android device tests on a local emulator, checking real results folders (integration)', () => {
  const project = 'tests/Android/Tests/Memoria.ToDo.Android.Tests.csproj';

  test('passes the emulator wrapper the results directory it was given', async () => {
    const sentinel = new Error('stop here');
    const directory = mkdtempSync(join(tmpdir(), 'memoria-results-'));
    const results = join(directory, 'device-results');
    try {
      let given;
      await assert.rejects(main(['--project', project, '--emulator', '--results-directory', results], {
        environment: {},
        emulatorSupport: async () => ({ available: true, reason: 'ok' }),
        withEmulator: async (run, options) => { given = { run, options }; throw sentinel; },
      }), error => error === sentinel);
      assert.equal(typeof given.run, 'function');
      assert.equal(given.options.resultsDirectory, results);
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });

  test('refuses a results directory that already exists, naming it, before starting the emulator', async () => {
    const directory = mkdtempSync(join(tmpdir(), 'memoria-results-'));
    try {
      await assert.rejects(main(['--project', project, '--emulator', '--results-directory', directory], {
        environment: {},
        emulatorSupport: async () => ({ available: true, reason: 'ok' }),
        withEmulator: () => assert.fail('no emulator may start'),
      }), error => error.message.includes(directory));
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });
});

describe('reading real device reports (integration)', () => {
  const reader = fileURLToPath(new URL('./android-device-tests/read-trx.ps1', import.meta.url));
  const report = '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010"><Results><UnitTestResult outcome="Passed"/></Results><ResultSummary outcome="Completed"><Counters total="1" executed="1" passed="1" failed="0" notExecuted="0"/></ResultSummary></TestRun>';
  const read = text => {
    const directory = mkdtempSync(join(tmpdir(), 'memoria-trx-'));
    try {
      const file = join(directory, 'report.trx');
      if (text !== undefined) writeFileSync(file, text);
      return JSON.parse(execFileSync('pwsh', ['-NoProfile', '-File', reader, file], {
        encoding: 'utf8', timeout: 120000, stdio: ['ignore', 'pipe', 'pipe'],
      }));
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  };
  test('reads and validates an actual namespaced passing TRX report', () => {
    const counts = read(report);
    assert.equal(counts.total, 1);
    assert.equal(counts.resultCount, 1);
    assert.equal(counts.passedResultCount, 1);
    validateResults(counts, 0);
  });
  for (const [reason, text] of [
    ['a missing file', undefined],
    ['malformed XML', '<TestRun>'],
    ['an external entity declaration', `<!DOCTYPE TestRun [<!ENTITY external SYSTEM "file:///not-a-test-resource">]>${report}`],
    ['a nonnumeric counter', report.replace('total="1"', 'total="unknown"')],
  ]) {
    test(`rejects ${reason}`, () => assert.throws(() => read(text)));
  }
});

describe('Android test framework selection (integration)', () => {
  const root = fileURLToPath(new URL('..', import.meta.url));
  for (const [target, framework] of [['pc', 'net11.0'], ['android', 'net11.0-android']]) {
    test(`selects only ${framework} before choosing sources and references`, () => {
      for (const project of ['src\\Android\\Configure\\Memoria.ToDo.Android.Configure.csproj', 'tests\\Android\\Tests\\Memoria.ToDo.Android.Tests.csproj']) {
        const result = JSON.parse(execFileSync('dotnet', ['msbuild', project, `-p:MemoriaAndroidTestTarget=${target}`,
          '-getProperty:TargetFramework,TargetFrameworks,DefaultItemExcludes'], { cwd: root, encoding: 'utf8', timeout: 120000 })).Properties;
        assert.equal(result.TargetFramework, framework);
        assert.equal(result.TargetFrameworks, '');
        assert.equal(result.DefaultItemExcludes.includes('**/*.Android.cs'), target === 'pc');
      }
    });

  }
});

describe('Android hosted toolchain setup (integration)', () => {
  test('installs the emulator host audio library before running Android device tests', () => {
    const workflow = readFileSync(new URL('../.github/workflows/android-tests.yml', import.meta.url), 'utf8');
    const job = workflow.split(/^  android-device-tests:\s*$/m)[1];
    const steps = job.split(/^      - /m).slice(1);
    const install = steps.findIndex(step => /sudo apt-get install\b[^\r\n]*\blibpulse0\b/.test(step));
    const deviceTests = steps.findIndex(step => /node \.agents\/android-device-tests\.mjs\b/.test(step));
    assert.ok(install >= 0, 'the Linux job must install libpulse0, which the emulator loads even without audio');
    assert.ok(deviceTests > install, 'the host library must be installed before the emulator runs');
  });

  test('creates private emulator homes without overwriting PowerShells built-in HOME', () => {
    const workflow = readFileSync(new URL('../.github/workflows/android-tests.yml', import.meta.url), 'utf8');
    const step = workflow.split('      - name: Install the pinned Android SDK and JDK into private directories')[1]
      .split('      - name:')[0];
    const body = step.match(/run:\s*\|\r?\n((?:          .*(?:\r?\n|$))+)/)[1].replace(/^ {10}/gm, '');
    const directory = mkdtempSync(join(tmpdir(), 'memoria-toolchain-'));
    try {
      const envFile = join(directory, 'environment');
      const source = [
        "$ErrorActionPreference='Stop'",
        'function dotnet { $global:LASTEXITCODE = 0 }',
        'function node { "INSTALL_ARGS:$($args -join \'|\')"; $global:LASTEXITCODE = 0 }',
        body,
        'Get-Content -LiteralPath $env:GITHUB_ENV',
      ].join('\n');
      const output = execFileSync('pwsh', ['-NoProfile', '-Command', source], {
        encoding: 'utf8', timeout: 120000, stdio: ['ignore', 'pipe', 'pipe'],
        env: { ...process.env, RUNNER_TEMP: directory, GITHUB_ENV: envFile },
      });
      assert.ok(output.includes(`ANDROID_USER_HOME=${join(directory, 'memoria-android-user')}`));
      assert.ok(output.includes(`INSTALL_ARGS:.agents/android-dependencies.mjs|--sdk|${join(directory, 'memoria-android-sdk')}|--jdk|${join(directory, 'memoria-jdk')}`));
      // --emulator refuses a device named by DEVICE, so the job must not name one.
      assert.ok(!/^DEVICE=/m.test(output));
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });
});

const applicationId = 'org.example.startup';
const launcher = `${applicationId}/crc64f00d.EntryActivity`;

function fakeCommands(options = {}) {
  const calls = [];
  const { fail = () => false, id = applicationId, framework = 'net11.0-android', pid = '4321\n', sdk, launch, foreground, resolved, events, waitOutput } = options;
  const component = launcher.replace(applicationId, id);
  const screen = `${id}/crc64f00d.ConfigureActivity`;
  const eventTag = 'wm_on_top_resumed_gained_called';
  const retainedEvents = events ?? [
    `${eventTag}: [123,crc64f00d.EntryActivity,topStateChangedWhenResumed]`,
    `${eventTag}: [456,crc64f00d.ConfigureActivity,topStateChangedWhenResumed]`,
  ];
  let pidReads = 0;
  let screenReady = false;
  const answer = ({ file, args, text }) => {
    const adb = /(^|[\\/])adb(\.exe)?$/.test(file);
    if (file === 'dotnet' && args[0] === 'msbuild') {
      const host = args[1].includes('Fake.Android.Tests');
      return JSON.stringify({ Properties: { TargetFramework: framework, ApplicationId: host ? 'org.example.host' : id, AndroidSdkDirectory: sdk, MemoriaIsTestProject: String(host) } });
    }
    if (file === 'pwsh') return JSON.stringify({ total: 1, executed: 1, passed: 1, failed: 0, notExecuted: 0, resultCount: 1, passedResultCount: 1, outcome: 'Completed' });
    if (!adb) return '';
    if (text.includes('pm clear')) return 'Success\n';
    if (text.includes('resolve-activity')) return resolved ?? `priority=0 preferredOrder=0 match=0x108000 specificIndex=-1 isDefault=false\n${component}\n`;
    if (text.includes('pidof')) return Array.isArray(pid) ? pid[Math.min(pidReads++, pid.length - 1)] : pid;
    if (args.includes('logcat')) {
      if (args.includes('-d')) return retainedEvents.join('\n');
      if (waitOutput !== undefined) return waitOutput;
      const quoted = args[args.indexOf('-e') + 1];
      assert.ok(quoted?.startsWith("'") && quoted.endsWith("'"), 'adb shell must preserve the event expression');
      const expression = new RegExp(quoted.slice(1, -1));
      const matching = retainedEvents.find(line => line.startsWith(`${eventTag}:`) && expression.test(line.slice(eventTag.length + 1).trim()));
      if (!matching) throw new Error('the screen event wait reached its bound');
      screenReady = true;
      return matching;
    }
    if (text.includes('dumpsys')) {
      return foreground ?? (screenReady
        ? `  ResumedActivity: ActivityRecord{1a2b u0 ${screen} t12}\n`
        : `    * Hist #0: ActivityRecord{1a2b u0 ${component} t12}\n`);
    }
    if (/\bstart\b/.test(text)) {
      return launch ?? `Starting: Intent { act=android.intent.action.MAIN cat=[android.intent.category.LAUNCHER] cmp=${component} }\nStatus: ok\nLaunchState: COLD\nActivity: ${component}\nTotalTime: 812\nWaitTime: 820\nComplete\n`;
    }
    return '';
  };
  const commands = (cwd, signal) => async (file, args, commandOptions) => {
    const call = { file, args, text: args.join(' '), signal };
    calls.push(call);
    if (fail(call)) throw new Error(`${file} ${args.slice(0, 2).join(' ')} failed: made-up failure`);
    return answer(call);
  };
  const isAdb = call => /(^|[\\/])adb(\.exe)?$/.test(call.file);
  return {
    calls, commands, execute: commands(),
    launches: () => calls.filter(call => isAdb(call) && /\bstart\b/.test(call.text)),
    clears: () => calls.filter(call => isAdb(call) && call.text.includes('pm clear')),
    adb: () => calls.filter(isAdb),
  };
}

describe('Android app startup check (unit)', () => {
  const run = (fake, overrides = {}) => startup.checkAppStartup({
    project: 'src/Android/App/Example.App.csproj', device: 'emulator-5554', properties: ['-p:Example=1'],
    execute: fake.execute, log: () => {}, ...overrides,
  });

  test('installs the app on the named emulator, clears only its data, launches its resolved launcher and accepts a running app in front', async () => {
    const fake = fakeCommands({ id: 'org.example.other' });
    const messages = [];
    await run(fake, { log: message => messages.push(message) });
    const query = fake.calls.find(call => call.args[0] === 'msbuild');
    assert.ok(query, 'the app project is queried before any device changes');
    assert.ok(query.args.includes('src/Android/App/Example.App.csproj') && query.args.includes('-p:Example=1'), 'the project is queried with the given properties');
    const install = fake.calls.findIndex(call => ['Debug', 'android-x64', 'EmbedAssembliesIntoApk=true'].every(part => call.text.includes(part)));
    const installed = fake.calls.findIndex(call => /install/i.test(call.text) && call.text.includes('emulator-5554') && call.args[0] !== 'msbuild');
    assert.ok(install >= 0, 'an embedded Debug android-x64 build is made');
    assert.ok(installed >= 0, 'it is installed on the named emulator');
    const [clear] = fake.clears();
    assert.equal(fake.clears().length, 1);
    assert.match(clear.text, /-s emulator-5554/);
    assert.ok(clear.args.at(-1) === 'org.example.other', 'only the project\'s own application id is cleared');
    const [launch] = fake.launches();
    assert.equal(fake.launches().length, 1);
    assert.ok(launch.args.includes('-W') && launch.args.includes('org.example.other/crc64f00d.EntryActivity'), 'the resolved launcher component is launched');
    assert.ok(installed < fake.calls.indexOf(clear) && fake.calls.indexOf(clear) < fake.calls.indexOf(launch));
    assert.ok(fake.adb().every(call => call.args.join(' ').startsWith('-s emulator-5554 ')), 'every adb command targets the emulator');
    assert.ok(messages.length > 0, 'the check logs what it does');
  });

  test('uses the projects Android SDK for startup commands when adb is not on PATH', async () => {
    const sdk = join('private tools', 'android-sdk');
    const fake = fakeCommands({ sdk });
    await run(fake);
    assert.ok(fake.adb().length > 0, 'startup is checked with the selected SDK tools');
    assert.ok(fake.adb().every(call => call.file === join(sdk, 'platform-tools', process.platform === 'win32' ? 'adb.exe' : 'adb')));
  });

  test('keeps build and installation on the build runner instead of the short startup runner', async () => {
    const fake = fakeCommands();
    const failure = new Error('the build runner reported an installation failure');
    await assert.rejects(run(fake, { build: async () => { throw failure; } }), error => error === failure);
    assert.deepEqual(fake.launches(), []);
  });

  for (const [what, overrides] of [
    ['a project that is not an Android one', { framework: 'net11.0' }],
    ['an invalid application id', { id: 'not valid' }],
  ]) {
    test(`rejects ${what} before installing, clearing or launching`, async () => {
      const fake = fakeCommands(overrides);
      await assert.rejects(run(fake));
      assert.deepEqual(fake.calls.filter(call => call.args[0] !== 'msbuild'), []);
    });
  }

  for (const [what, fail] of [
    ['the install fails', call => call.args[0] !== 'msbuild' && /install/i.test(call.text)],
    ['clearing the app\'s data fails', call => call.text.includes('pm clear')],
  ]) {
    test(`rejects without launching when ${what}`, async () => {
      const fake = fakeCommands({ fail });
      await assert.rejects(run(fake), /failed/);
      assert.deepEqual(fake.launches(), []);
    });
  }

  for (const [what, overrides] of [
    ['no launcher resolves', { resolved: 'No activity found\n' }],
    ['the launch reports an error', { launch: 'Starting: Intent { cmp=x }\nError: Activity class {x} does not exist.\n' }],
    ['the launch times out', { launch: 'Starting: Intent { cmp=x }\nStatus: timeout\nLaunchState: UNKNOWN (0)\nWaitTime: 30000\n' }],
    ['the launch reports no status', { launch: 'Starting: Intent { cmp=x }\n' }],
    ['the app process is gone, as after a crash', { pid: '' }],
    ['another app is in front', {
      foreground: `  ResumedActivity: ActivityRecord{9c u0 com.android.launcher3/.Launcher t1}\n    * Hist #0: ActivityRecord{1a2b u0 ${launcher} t12}\n` }],
  ]) {
    test(`rejects when ${what}`, async () => {
      await assert.rejects(run(fakeCommands(overrides)));
    });
  }

  test('accepts startup only after the launcher hands off to an app screen', async () => {
    const fake = fakeCommands();
    await run(fake);
    const wait = fake.adb().find(call => call.args.includes('logcat') && !call.args.includes('-d'));
    assert.ok(wait, 'startup waits for Android to report the destination screen');
    assert.ok(wait.args.includes('events') && wait.args.includes('--pid=4321') && wait.args.includes('-m') && wait.args.includes('1'));
    assert.ok(wait.args.includes('wm_on_top_resumed_gained_called:I') && wait.args.includes("'*:S'"), 'only the foreground lifecycle event completes the wait');
    assert.ok(!wait.args.includes('-T') && !wait.args.includes('-t'), 'events already recorded before the wait must remain eligible');
  });

  test('accepts a destination event retained before the wait even when newer events are unrelated', async () => {
    const fake = fakeCommands({ events: [
      'wm_on_top_resumed_gained_called: [456,crc64f00d.ConfigureActivity,topStateChangedWhenResumed]',
      ...Array.from({ length: 20 }, (_, i) => `wm_on_paused_called: [${i},crc64f00d.EntryActivity,performPause]`),
    ] });
    await run(fake);
  });

  for (const [what, overrides] of [
    ['the launcher is the only screen that became foreground', { events: ['wm_on_top_resumed_gained_called: [123,crc64f00d.EntryActivity,topStateChangedWhenResumed]'] }],
    ...[
      ['the wait reports the launcher instead of a destination', 'wm_on_top_resumed_gained_called: [123,crc64f00d.EntryActivity,topStateChangedWhenResumed]'],
      ['the wait returns an unreadable event', 'unexpected event output'],
      ['the wait returns no event', ''],
    ].map(([what, waitOutput]) => [what, {
      waitOutput,
      foreground: `  ResumedActivity: ActivityRecord{1a2b u0 ${applicationId}/crc64f00d.ConfigureActivity t12}\n`,
    }]),
    ['the process restarts during the wait', { pid: ['4321\n', '9876\n'] }],
    ['the process exits during the wait', { pid: ['4321\n', ''] }],
    ['the app has more than one process id', { pid: '4321 9876\n' }],
    ['only a task-local resumed activity names the app', { foreground: `  topResumedActivity=ActivityRecord{1a2b u0 ${applicationId}/crc64f00d.ConfigureActivity t12}\n` }],
    ['the entry screen remains in front', { foreground: `  ResumedActivity: ActivityRecord{1a2b u0 ${launcher} t12}\n` }],
    ['no system-wide resumed activity exists', { foreground: '  ResumedActivity: null\n' }],
  ]) {
    test(`rejects redirected startup when ${what}`, async () => {
      await assert.rejects(run(fakeCommands(overrides)));
    });
  }

  test('normalizes a relative launcher name and excludes it from destination events', async () => {
    const fake = fakeCommands({
      resolved: `${applicationId}/.EntryActivity\n`,
      events: [
        `wm_on_top_resumed_gained_called: [123,${applicationId}.EntryActivity,topStateChangedWhenResumed]`,
        `wm_on_top_resumed_gained_called: [456,${applicationId}.ConfigureActivity,topStateChangedWhenResumed]`,
      ],
      foreground: `  ResumedActivity: ActivityRecord{1a2b u0 ${applicationId}/.ConfigureActivity t12}\n`,
    });
    await run(fake);
    assert.ok(fake.adb().some(call => call.args.includes('logcat') && !call.args.includes('-d')));
  });

  test('treats launcher class punctuation literally when waiting for another screen', async () => {
    const fake = fakeCommands({
      resolved: `${applicationId}/crc64f00d.Entry$Activity\n`,
      events: [
        'wm_on_top_resumed_gained_called: [123,crc64f00d.Entry$Activity,topStateChangedWhenResumed]',
        'wm_on_top_resumed_gained_called: [456,crc64f00d.ConfigureActivity,topStateChangedWhenResumed]',
      ],
    });
    await run(fake);
  });

  test('includes screen events and foreground state when the destination wait fails', async () => {
    const fake = fakeCommands({
      fail: call => call.args.includes('logcat') && !call.args.includes('-d'),
      foreground: '  ResumedActivity: null\n',
    });
    await assert.rejects(run(fake), error => {
      assert.match(error.message, /made-up failure/);
      assert.match(error.message, /wm_on_top_resumed_gained_called/);
      assert.match(error.message, /ResumedActivity: null/);
      return true;
    });
  });

  test('preserves the startup failure when reading diagnostic events also fails', async () => {
    const fake = fakeCommands({ fail: call => call.args.includes('logcat'), foreground: '  ResumedActivity: null\n' });
    await assert.rejects(run(fake), error => {
      assert.match(error.message, /made-up failure/);
      assert.match(error.message, /diagnostic.*failed|could not.*events/i);
      assert.match(error.message, /ResumedActivity: null/);
      return true;
    });
  });
});

const inFolder = async body => {
  const directory = mkdtempSync(join(tmpdir(), 'memoria-device-'));
  try {
    return await body(join(directory, 'results'), directory);
  } finally {
    rmSync(directory, { recursive: true, force: true });
  }
};

// These run main's real file reads and temporary folder with made-up commands, so they are integration tests. They start no
// emulator, device or build. The test host project is a name no real project has, so a main that ignores the injected
// commands fails fast instead of building anything.
describe('Android app startup check within the emulator run (integration)', () => {
  const host = 'tests/Android/Tests/Fake.Android.Tests.csproj';
  const emulator = { emulatorSupport: async () => ({ available: true, reason: 'ok' }), environment: {} };
  const runOnEmulator = (fake, results) => main(['--project', host, '--emulator', '--results-directory', results], {
    ...emulator, createCommands: fake.commands, withEmulator: run => run({ device: 'emulator-5554' }),
  });
  const testHostRan = fake => fake.calls.some(call => call.args[0] === 'test');

  test('launches the production app, never the test host, within the emulator run and still runs the tests', () => inFolder(async results => {
    const fake = fakeCommands({ id: 'org.example.production' });
    await runOnEmulator(fake, results);
    const [launch] = fake.launches();
    assert.equal(fake.launches().length, 1, 'the real app is launched once');
    assert.ok(launch.text.includes('emulator-5554') && launch.text.includes('org.example.production/'));
    assert.ok(launch.signal instanceof AbortSignal, 'its commands use the test hang bound');
    assert.ok(fake.clears().every(call => call.args.at(-1) === 'org.example.production'), 'the test host is not cleared');
    assert.ok(testHostRan(fake));
  }));

  test('fails the emulator run without running the tests when the real app crashes at startup', () => inFolder(async results => {
    const fake = fakeCommands({ pid: '' });
    await assert.rejects(runOnEmulator(fake, results));
    assert.equal(fake.launches().length, 1);
    assert.ok(!testHostRan(fake));
  }));

  test('leaves an attached device alone: no installing, clearing or launching of the real app', () => inFolder(async results => {
    const fake = fakeCommands();
    await main(['--project', host, '--device', 'R58M123', '--results-directory', results], { environment: {}, createCommands: fake.commands });
    assert.ok(testHostRan(fake));
    assert.deepEqual(fake.launches(), []);
    assert.deepEqual(fake.clears(), []);
    assert.ok(!fake.calls.some(call => call.text.includes('org.example.startup') && /install/i.test(call.text)));
  }));
});

// These run main's real file reads with made-up commands, so they are integration tests; they start no emulator, device or
// build. Each path runs against the repository's own hang bound, and against a temporary copy of the repository's files with
// another bound, so a script that ignores Directory.Build.props fails too.
describe('Android device run data wait (integration)', () => {
  const host = 'tests/Android/Tests/Fake.Android.Tests.csproj';
  const repositoryBound = Number(/--hangdump-timeout (\d+)m/.exec(readFileSync('Directory.Build.props', 'utf8'))[1]);
  const paths = {
    'on the emulator': (fake, results) => main(['--project', host, '--emulator', '--results-directory', results], {
      emulatorSupport: async () => ({ available: true, reason: 'ok' }), environment: {},
      createCommands: fake.commands, withEmulator: run => run({ device: 'emulator-5554' }),
    }),
    'on an attached device': (fake, results) => main(['--project', host, '--device', 'R58M123', '--results-directory', results], {
      environment: {}, createCommands: fake.commands,
    }),
  };
  const deviceTest = fake => fake.calls.find(call => call.args[0] === 'test');
  const inCopyWithBound = (minutes, body) => inFolder(async (results, directory) => {
    mkdirSync(join(directory, 'tests', 'Testing', 'Kinds'), { recursive: true });
    mkdirSync(join(directory, '.agents'));
    for (const file of ['global.json', 'tests/Testing/Kinds/TestKinds.cs', '.agents/release-platforms.json']) copyFileSync(file, join(directory, file));
    writeFileSync(join(directory, 'Directory.Build.props'), `<Project><PropertyGroup><MemoriaDumpArguments>--hangdump --hangdump-timeout ${minutes}m --crashdump</MemoriaDumpArguments></PropertyGroup></Project>`);
    const original = process.cwd();
    process.chdir(directory);
    try {
      return await body(results);
    } finally {
      process.chdir(original);
    }
  });

  for (const [where, run] of Object.entries(paths)) {
    test(`uses the repository hang bound for test data rather than the whole device command, ${where}`, () => inFolder(async results => {
      const fake = fakeCommands();
      await run(fake, results);
      const command = deviceTest(fake);
      assert.ok(command.args.includes(`-p:DeviceRunnersDataTimeout=${repositoryBound * 60}`), `the data wait is ${repositoryBound * 60} seconds`);
      assert.equal(command.signal, undefined, 'the hang bound does not cap the whole device command');
    }));

    test(`reads the data wait from the hang bound in Directory.Build.props, not a fixed value, ${where}`, () => inCopyWithBound(7, async results => {
      const fake = fakeCommands();
      await run(fake, results);
      assert.ok(deviceTest(fake).args.includes('-p:DeviceRunnersDataTimeout=420'));
    }));

    test(`still fails the run when the device command fails, ${where}`, () => inFolder(async results => {
      const fake = fakeCommands({ fail: call => call.args[0] === 'test' });
      await assert.rejects(run(fake, results), /failed/);
    }));
  }
});

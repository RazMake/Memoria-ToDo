// Owns the Android emulator for your PC and the Linux job alike.
// Design: docs/architecture/technology-stack.md, "A local emulator runs the device tests only when Windows Hypervisor Platform is on".
import { execFile, spawn } from 'node:child_process';
import { closeSync, openSync } from 'node:fs';
import { access, constants, mkdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { setTimeout as sleep } from 'node:timers/promises';
import { messageOf } from './github-runs.mjs';
import { withCleanup } from './with-cleanup.mjs';

const hypervisorFeature = 'HypervisorPlatform';
const enabledState = 1; // Win32_OptionalFeature.InstallState
const disabledState = 2;
const systemImage = 'system-images;android-36;google_apis;x86_64';
const avdName = 'memoria-tests';
const port = 5554;
const device = `emulator-${port}`;
const windows = process.platform === 'win32';

// Time bounds, in milliseconds. The boot ones are the Linux job's.
const installTimeoutMs = 600_000;
const toolTimeoutMs = 60_000;
const bootTimeoutMs = 180_000;
const bootPollTimeoutMs = 15_000;
const bootPollIntervalMs = 1_000;
const logcatTimeoutMs = 15_000;
const logcatLines = 5000;

// ---------- whether this machine can run the emulator ----------

const turnOnWindowsHypervisorPlatform = 'Turn it on from an elevated PowerShell with '
  + `\`Enable-WindowsOptionalFeature -Online -FeatureName ${hypervisorFeature}\`, then restart Windows.`;

/** Reads the feature's InstallState through CIM, which needs no administrator rights (Get-WindowsOptionalFeature does). */
async function readFeatureStateFromWindows(name) {
  const command = `(Get-CimInstance -ClassName Win32_OptionalFeature -Filter "Name='${name}'").InstallState`;
  const stdout = await new Promise((resolve, reject) => {
    execFile('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', command],
      { encoding: 'utf8', timeout: toolTimeoutMs, windowsHide: true }, (error, output, stderr) => {
        if (error) reject(new Error(stderr.trim() || error.message));
        else resolve(output);
      });
  });
  const text = stdout.trim();
  return /^\d+$/.test(text) ? Number(text) : undefined;
}

async function kvmIsUsable() {
  try {
    await access('/dev/kvm', constants.R_OK | constants.W_OK);
    return true;
  } catch {
    return false;
  }
}

/** Says whether this machine can run the emulator: `{ available, reason }`. Rejects when it can't tell. */
export async function emulatorSupport({
  platform = process.platform, readFeatureState = readFeatureStateFromWindows, canUseKvm = kvmIsUsable,
} = {}) {
  if (platform === 'win32') {
    let state;
    try {
      state = await readFeatureState(hypervisorFeature);
    } catch (error) {
      throw new Error(`Could not read whether Windows Hypervisor Platform (${hypervisorFeature}) is on: ${messageOf(error)}`, { cause: error });
    }
    if (state === enabledState) return { available: true, reason: 'Windows Hypervisor Platform is on.' };
    if (state === disabledState) {
      return { available: false, reason: `Windows Hypervisor Platform (${hypervisorFeature}) is off, and the Android emulator needs it. ${turnOnWindowsHypervisorPlatform}` };
    }
    throw new Error(`The state of Windows Hypervisor Platform (${hypervisorFeature}) is unknown: ${String(state)}.`);
  }
  if (platform === 'linux') {
    return await canUseKvm()
      ? { available: true, reason: '/dev/kvm can be used.' }
      : { available: false, reason: '/dev/kvm cannot be read and written, so the Android emulator has no hardware acceleration.' };
  }
  return { available: false, reason: `The Android emulator is only supported on Windows and Linux, not ${platform}.` };
}

// ---------- the real processes ----------

/** Runs one command to completion, bounded by `timeoutMs`. Resolves with its exit code instead of rejecting on one. */
function runBoundedProcess(command, args, { env, timeoutMs, input, signal } = {}) {
  // Node refuses to start a .bat file without a shell, so those run through one, with every part quoted.
  const needsShell = windows && /\.(bat|cmd)$/i.test(command);
  const [file, fileArgs] = needsShell ? [`"${command}"`, args.map(argument => `"${argument}"`)] : [command, args];
  return new Promise(resolve => {
    const child = execFile(file, fileArgs, {
      env: { ...process.env, ...env }, timeout: timeoutMs, signal, maxBuffer: 32 * 1024 * 1024, encoding: 'utf8', windowsHide: true, shell: needsShell,
    }, (error, stdout, stderr) => {
      if (!error) resolve({ code: 0, stdout, stderr });
      else resolve({ code: typeof error.code === 'number' ? error.code : 1, stdout, stderr: `${stderr}${error.killed ? `\nTimed out after ${timeoutMs} ms.` : `\n${error.message}`}` });
    });
    child.stdin.on('error', () => {});
    child.stdin.end(input ?? '');
  });
}

/** Starts a command in the background, writing its output to `logPath`. */
function startBackgroundProcess(command, args, { env, logPath } = {}) {
  const output = openSync(logPath, 'w');
  let child;
  try {
    child = spawn(command, args, { env: { ...process.env, ...env }, stdio: ['ignore', output, output], windowsHide: true });
  } finally {
    closeSync(output);
  }
  const exited = new Promise(resolve => child.once('close', code => resolve(code)));
  child.once('error', error => process.stderr.write(`The emulator process failed: ${messageOf(error)}\n`));
  return {
    exited,
    async stop() {
      if (child.exitCode !== null || child.signalCode !== null || child.pid === undefined) return;
      let timer;
      if (windows) {
        // The emulator program starts the emulator proper as a child, so stop the whole tree.
        await new Promise(resolve => execFile('taskkill', ['/pid', String(child.pid), '/T', '/F'], { windowsHide: true }, resolve));
      } else {
        child.kill('SIGTERM');
        timer = setTimeout(() => child.kill('SIGKILL'), toolTimeoutMs);
      }
      await exited;
      clearTimeout(timer);
    },
  };
}

// ---------- running a command on the emulator ----------

const executable = name => (windows ? `${name}.exe` : name);

function defaultFolders(environment) {
  const base = environment.LOCALAPPDATA ? join(environment.LOCALAPPDATA, 'Memoria-ToDo') : undefined;
  const folder = (variable, name) => {
    const found = environment[variable] ?? (base && join(base, name));
    if (!found) throw new Error(`Set ${variable}: there is no %LOCALAPPDATA% to hold the ${name} folder.`);
    return found;
  };
  return {
    sdkRoot: () => folder('ANDROID_HOME', 'android-sdk'),
    privateHome: () => folder('ANDROID_USER_HOME', 'android-user'),
    javaHome: environment.JAVA_HOME ?? (base && join(base, 'jdk')),
  };
}

const succeeded = (result, what) => {
  if (result.code !== 0) throw new Error(`${what} failed with exit code ${result.code}: ${(result.stderr || result.stdout).trim()}`);
  return result;
};

/**
 * Boots the emulator, calls `run({ device })`, saves a bounded Logcat and the emulator's own output into `resultsDirectory`,
 * and always stops the emulator. Fails, running nothing, when the machine can't run the emulator or the emulator can't boot.
 */
export async function withEmulator(run, {
  resultsDirectory,
  emulatorSupport: checkSupport = emulatorSupport,
  sdkRoot,
  privateHome,
  runProcess = runBoundedProcess,
  startProcess = startBackgroundProcess,
  writeFile: save = writeFile,
  makeDirectory = directory => mkdir(directory, { recursive: true }),
  log = line => process.stdout.write(`${line}\n`),
} = {}) {
  const support = await checkSupport();
  if (!support.available) throw new Error(support.reason);

  const folders = defaultFolders(process.env);
  sdkRoot ??= folders.sdkRoot();
  privateHome ??= folders.privateHome();
  const avdHome = join(privateHome, 'avd');
  const env = {
    ANDROID_HOME: sdkRoot, ANDROID_SDK_ROOT: sdkRoot, ANDROID_USER_HOME: privateHome, ANDROID_AVD_HOME: avdHome,
    ...(folders.javaHome && { JAVA_HOME: folders.javaHome }),
  };
  const sdkTool = (folder, name, extension) => join(sdkRoot, ...folder, windows ? `${name}${extension}` : name);
  const sdkmanager = sdkTool(['cmdline-tools', 'latest', 'bin'], 'sdkmanager', '.bat');
  const avdmanager = sdkTool(['cmdline-tools', 'latest', 'bin'], 'avdmanager', '.bat');
  const emulator = join(sdkRoot, 'emulator', executable('emulator'));
  const adb = join(sdkRoot, 'platform-tools', executable('adb'));
  const bounded = (command, args, timeoutMs, what, options = {}) => runProcess(command, args, { env, timeoutMs, ...options })
    .then(result => succeeded(result, what));

  await makeDirectory(resultsDirectory);
  await makeDirectory(avdHome);

  // The emulator always uses emulator-5554, so a device already there is not ours, such as Android Studio's. The boot waits
  // need adb too, so a listing that fails fails the run.
  const listed = await bounded(adb, ['devices'], toolTimeoutMs, 'Listing the devices adb sees');
  if (listed.stdout.split(/\r?\n/).some(line => line.split(/\s+/)[0] === device)) {
    throw new Error(`${device} is already listed by adb, so it is not an emulator this script started. Close that emulator and run again.`);
  }

  log(`Installing the Android emulator and ${systemImage} into ${sdkRoot}`);
  await bounded(sdkmanager, [`--sdk_root=${sdkRoot}`, 'emulator', systemImage], installTimeoutMs, 'Installing the emulator and system image');
  const version = (await bounded(emulator, ['-version'], toolTimeoutMs, 'Reading the emulator version')).stdout
    .split(/\r?\n/).find(line => /version/i.test(line));
  log(`Android emulator version: ${version?.trim() ?? 'not reported'}`);

  log(`Creating the emulator device ${avdName} in ${avdHome}`);
  await bounded(avdmanager, ['create', 'avd', '--force', '--name', avdName, '--package', systemImage], toolTimeoutMs,
    'Creating the emulator device', { input: 'no\n' });
  await bounded(emulator, ['-accel-check'], toolTimeoutMs, 'The emulator hardware acceleration check');

  log(`Booting the emulator ${device} without a window`);
  const running = startProcess(emulator, ['-avd', avdName, '-port', String(port), '-no-window', '-gpu', 'swiftshader_indirect',
    '-no-snapshot', '-no-audio', '-no-boot-anim'], { env, logPath: join(resultsDirectory, 'emulator.log') });

  // The emulator process ending before the command runs fails the boot at once instead of waiting out the timeouts, and stops
  // the boot command still waiting, which would otherwise outlive the run.
  const boot = new AbortController();
  let exitError;
  const earlyExit = running.exited.then(code => {
    exitError = new Error(`The emulator process exited with ${code === null ? 'no exit code' : `code ${code}`} before it finished booting. See ${join(resultsDirectory, 'emulator.log')}.`);
    boot.abort();
    throw exitError;
  });
  earlyExit.catch(() => {}); // Only the boot waits below care; after them the exit is an ordinary stop.
  const unlessExited = wait => {
    wait.catch(() => {}); // If the exit wins the race, the wait's own later failure is not news.
    return Promise.race([wait, earlyExit]).catch(error => { throw exitError ?? error; });
  };
  const { signal } = boot;

  return withCleanup(async () => {
    await unlessExited(bounded(adb, ['-s', device, 'wait-for-device'], bootTimeoutMs, 'Waiting for the emulator device', { signal }));
    const deadline = Date.now() + bootTimeoutMs;
    for (;;) {
      const remaining = deadline - Date.now();
      if (remaining <= 0) throw new Error(`The emulator did not finish booting within ${bootTimeoutMs} ms.`);
      const booted = await unlessExited(bounded(adb, ['-s', device, 'shell', 'getprop', 'sys.boot_completed'], Math.min(remaining, bootPollTimeoutMs),
        'Checking whether the emulator finished booting', { signal }));
      if (booted.stdout.trim() === '1') break;
      await unlessExited(sleep(bootPollIntervalMs, undefined, { signal }));
    }
    log(`The emulator ${device} is ready`);
    return run({ device });
  }, () => withCleanup(async () => {
    try {
      const logcat = await bounded(adb, ['-s', device, 'logcat', '-d', '-t', String(logcatLines)], logcatTimeoutMs, 'Reading Logcat');
      await save(join(resultsDirectory, 'logcat.txt'), logcat.stdout);
    } catch (error) {
      log(`Could not save Logcat: ${messageOf(error)}`);
    }
  }, async () => {
    log(`Stopping the emulator ${device}`);
    await running.stop();
  }));
}

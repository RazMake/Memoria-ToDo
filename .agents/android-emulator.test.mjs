// Tests for android-emulator.mjs. Design: docs/architecture/technology-stack.md, "A local emulator runs the device tests
// only when Windows Hypervisor Platform is on". Unit tests give made-up readings and fake processes: no I/O, no process.
//
// Contract the tests rely on (the coder may rename the seams in the tests' fixtures, not the behaviors):
//   emulatorSupport({ platform?, readFeatureState?(name) -> 'Enabled' | 'Disabled' | ..., canUseKvm?() -> boolean })
//       -> Promise<{ available: boolean, reason: string }>. Each seam defaults to the real reading.
//   withEmulator(run, { resultsDirectory, emulatorSupport?, sdkRoot?, privateHome?,
//       runProcess?(command, args, { env?, timeoutMs? }) -> Promise<{ code, stdout, stderr }>,   one bounded process to completion
//       startProcess?(command, args, { env? }) -> { stop(): Promise<void>, exited: Promise<number|null> },   the background emulator; `exited` settles when its process ends
//       (adb "devices" is also run, before anything is installed or started, to see whether emulator-5554 is already listed)
//       writeFile?(path, text), makeDirectory?(path), log?(line) })
//       -> Promise<what run returns>. `run` gets { device } and is awaited. Every wait on the device is one runProcess call
//       with a finite timeoutMs, and a non-zero code from it fails the boot.
import assert from 'node:assert/strict';
import { basename } from 'node:path';
import { describe, test } from 'node:test';
import { emulatorSupport, withEmulator } from './android-emulator.mjs';

const hypervisorFeature = 'HypervisorPlatform';

describe('the check for whether this machine can run the emulator (unit)', () => {
  // readFeatureState returns the feature's Win32_OptionalFeature InstallState: 1 enabled, 2 disabled, anything else unknown.
  const onWindows = state => ({ platform: 'win32', readFeatureState: async name => (name === hypervisorFeature ? state : assert.fail(`asked ${name}`)) });

  test('is available on Windows when Windows Hypervisor Platform is enabled', async () => {
    assert.equal((await emulatorSupport(onWindows(1))).available, true);
  });

  test('is unavailable on Windows when Windows Hypervisor Platform is disabled, naming the feature and how to turn it on', async () => {
    const result = await emulatorSupport(onWindows(2));
    assert.equal(result.available, false);
    assert.match(result.reason, /Windows Hypervisor Platform|HypervisorPlatform/);
    assert.match(result.reason, /enable|turn.*on/i);
  });

  for (const state of [3, 0, undefined, null, 'Enabled']) {
    test(`fails, naming the feature, when its state is unknown (${String(state)}), never answering unavailable`, async () => {
      await assert.rejects(emulatorSupport(onWindows(state)), /Windows Hypervisor Platform|HypervisorPlatform/);
    });
  }

  test('fails with the reading\'s error when the feature cannot be read', async () => {
    await assert.rejects(emulatorSupport({ platform: 'win32', readFeatureState: async () => { throw new Error('CIM unavailable'); } }), /CIM unavailable/);
  });

  test('is available on Linux when /dev/kvm can be read and written', async () => {
    assert.equal((await emulatorSupport({ platform: 'linux', canUseKvm: async () => true })).available, true);
  });

  test('is unavailable on Linux when /dev/kvm cannot be used, naming /dev/kvm', async () => {
    const result = await emulatorSupport({ platform: 'linux', canUseKvm: async () => false });
    assert.equal(result.available, false);
    assert.match(result.reason, /\/dev\/kvm/);
  });

  test('is unavailable on any other system, with a reason', async () => {
    const result = await emulatorSupport({ platform: 'darwin' });
    assert.equal(result.available, false);
    assert.ok(result.reason.length > 0);
  });
});

describe('running a command on the emulator (unit)', () => {
  const image = 'system-images;android-36;google_apis;x86_64';
  const resultsDirectory = 'results-folder';

  /** A machine that answers like a healthy one until `answer` says otherwise for a command. */
  function machine({ answer = () => undefined, support = { available: true, reason: '' }, exits } = {}) {
    const state = { runs: [], started: [], stopped: 0, written: [], logs: [] };
    const toolOf = command => basename(command).replace(/\.(bat|exe|cmd)$/, '');
    const dependencies = {
      resultsDirectory,
      sdkRoot: 'sdk-root',
      privateHome: 'private-home',
      emulatorSupport: async () => support,
      runProcess: async (command, args, options = {}) => {
        const call = { command, tool: toolOf(command), args, options };
        state.runs.push(call);
        const custom = answer(call);
        if (custom) return { stderr: '', stdout: '', ...custom };
        if (call.tool === 'adb' && args.includes('logcat')) return { code: 0, stdout: 'LOGCAT-LINES', stderr: '' };
        if (call.tool === 'emulator' && args.includes('-version')) return { code: 0, stdout: 'Android emulator version 35.4.9.0 (build_id 1)', stderr: '' };
        return { code: 0, stdout: '1\n', stderr: '' };
      },
      startProcess: (command, args, options = {}) => {
        state.started.push({ command, args, options });
        return { stop: async () => { state.stopped++; }, exited: exits ?? new Promise(() => {}) };
      },
      writeFile: async (path, text) => { state.written.push({ path, text }); },
      makeDirectory: async () => {},
      log: line => state.logs.push(line),
    };
    return { state, dependencies, toolCalls: tool => state.runs.filter(call => call.tool === tool) };
  }
  const fails = tool => call => (call.tool === tool ? { code: 1 } : undefined);
  const failsWhenAsked = (tool, word) => call => (call.tool === tool && call.args.includes(word) ? { code: 1 } : undefined);
  const neverRun = () => assert.fail('the command must not run');

  test('returns what the command returns', async () => {
    const { dependencies } = machine();
    assert.equal(await withEmulator(async () => 'the result', dependencies), 'the result');
  });

  test('gives the command the emulator device it can reach', async () => {
    const { dependencies } = machine();
    let given;
    await withEmulator(async device => { given = device; }, dependencies);
    assert.match(given.device, /^emulator-\d+$/);
  });

  test('installs the emulator and the pinned system image through sdkmanager', async () => {
    const { dependencies, toolCalls } = machine();
    await withEmulator(async () => {}, dependencies);
    const installs = toolCalls('sdkmanager').filter(call => call.args.includes(image));
    assert.equal(installs.length, 1);
    assert.ok(installs[0].args.includes('emulator'));
  });

  test('installs into the Android SDK it is given', async () => {
    const { dependencies, toolCalls } = machine();
    await withEmulator(async () => {}, dependencies);
    assert.ok(toolCalls('sdkmanager')[0].command.includes('sdk-root'));
  });

  test('creates the emulator device from the pinned image in a private home the emulator also uses', async () => {
    const { dependencies, toolCalls, state } = machine();
    await withEmulator(async () => {}, dependencies);
    const create = toolCalls('avdmanager').find(call => call.args.includes('create'));
    assert.ok(create.args.includes(image));
    assert.ok(create.options.env.ANDROID_AVD_HOME);
    assert.ok(create.options.env.ANDROID_USER_HOME);
    assert.equal(state.started[0].options.env.ANDROID_AVD_HOME, create.options.env.ANDROID_AVD_HOME);
  });

  test('boots the emulator without a window, a snapshot, or audio', async () => {
    const { dependencies, state } = machine();
    await withEmulator(async () => {}, dependencies);
    assert.equal(state.started.length, 1);
    for (const flag of ['-no-window', '-no-snapshot', '-no-audio']) assert.ok(state.started[0].args.includes(flag), flag);
  });

  test('bounds every wait for the device', async () => {
    const { dependencies, toolCalls } = machine();
    await withEmulator(async () => {}, dependencies);
    const waits = toolCalls('adb').filter(call => call.args.includes('wait-for-device') || call.args.includes('getprop'));
    assert.ok(waits.length >= 2);
    for (const call of waits) assert.ok(Number.isFinite(call.options.timeoutMs) && call.options.timeoutMs > 0, call.args.join(' '));
  });

  test('logs the emulator version', async () => {
    const { dependencies, state } = machine();
    await withEmulator(async () => {}, dependencies);
    assert.ok(state.logs.some(line => line.includes('35.4.9.0')), state.logs.join('\n'));
  });

  test('saves the Logcat into the results directory after a run', async () => {
    const { dependencies, state } = machine();
    await withEmulator(async () => {}, dependencies);
    const saved = state.written.find(file => file.text.includes('LOGCAT-LINES'));
    assert.ok(saved?.path.startsWith(resultsDirectory), JSON.stringify(state.written));
  });

  test('saves the Logcat when the command fails', async () => {
    const { dependencies, state } = machine();
    await assert.rejects(withEmulator(async () => { throw new Error('tests failed'); }, dependencies));
    assert.ok(state.written.some(file => file.text.includes('LOGCAT-LINES')));
  });

  test('stops the emulator it started after the command succeeds', async () => {
    const { dependencies, state } = machine();
    await withEmulator(async () => {}, dependencies);
    assert.equal(state.stopped, 1);
  });

  test('stops the emulator and rethrows the failure when the command fails', async () => {
    const { dependencies, state } = machine();
    await assert.rejects(withEmulator(async () => { throw new Error('tests failed'); }, dependencies), /tests failed/);
    assert.equal(state.stopped, 1);
  });

  for (const [word, step] of [['wait-for-device', /Waiting for the emulator device failed/], ['shell', /Checking whether the emulator finished booting failed/]]) {
    test(`fails, runs nothing, and stops the emulator when the boot check "${word}" fails`, async () => {
      const { dependencies, state } = machine({ answer: failsWhenAsked('adb', word) });
      let ran = false;
      await assert.rejects(withEmulator(async () => { ran = true; }, dependencies), step);
      assert.equal(ran, false, 'the command must not run');
      assert.equal(state.stopped, 1);
    });
  }

  test('fails and runs nothing when the emulator reports no hardware acceleration', async () => {
    const { dependencies, state } = machine({ answer: failsWhenAsked('emulator', '-accel-check') });
    let ran = false;
    await assert.rejects(withEmulator(async () => { ran = true; }, dependencies), /hardware acceleration check failed/);
    assert.equal(ran, false, 'the command must not run');
    assert.equal(state.stopped, state.started.length);
  });

  test('fails, runs nothing, and starts no emulator when installing the system image fails', async () => {
    const { dependencies, state } = machine({ answer: fails('sdkmanager') });
    await assert.rejects(withEmulator(neverRun, dependencies));
    assert.equal(state.started.length, 0);
  });

  test('fails, runs nothing, and starts no emulator when creating the device fails', async () => {
    const { dependencies, state } = machine({ answer: fails('avdmanager') });
    await assert.rejects(withEmulator(neverRun, dependencies));
    assert.equal(state.started.length, 0);
  });

  test('refuses with the check\'s reason before installing or starting anything when the machine cannot run the emulator', async () => {
    const { dependencies, state } = machine({ support: { available: false, reason: 'Windows Hypervisor Platform is off.' } });
    await assert.rejects(withEmulator(neverRun, dependencies), /Windows Hypervisor Platform is off/);
    assert.deepEqual([state.runs.length, state.started.length], [0, 0]);
  });

  // `adb devices` lists "<serial>\t<state>" lines after a header. The emulator always uses emulator-5554, so a device already at that
  // address is one this script did not start, such as Android Studio's, and its readiness would pass for the wrong emulator.
  const listing = (...lines) => call => (call.tool === 'adb' && call.args.includes('devices')
    ? { code: 0, stdout: ['List of devices attached', ...lines, '', ''].join('\n') } : undefined);

  for (const state of ['device', 'offline']) {
    test(`refuses to start, naming emulator-5554, when adb already lists it as ${state}, and never runs the command or starts an emulator`, async () => {
      const { dependencies, state: seen } = machine({ answer: listing(`emulator-5554\t${state}`) });
      await assert.rejects(withEmulator(neverRun, dependencies), /emulator-5554/);
      assert.equal(seen.started.length, 0);
    });
  }

  test('starts its own emulator when adb lists other devices but not emulator-5554', async () => {
    const { dependencies, state } = machine({ answer: listing('emulator-5556\tdevice', 'R58M12ABCDE\tdevice') });
    await withEmulator(async () => {}, dependencies);
    assert.equal(state.started.length, 1);
  });

  test('fails, saying it could not list the devices, without running the command or starting an emulator when adb devices fails', async () => {
    const { dependencies, state } = machine({
      answer: call => (call.tool === 'adb' && call.args.includes('devices') ? { code: 1, stderr: 'adb: not found' } : undefined),
    });
    await assert.rejects(withEmulator(neverRun, dependencies), /devices|adb/i);
    assert.equal(state.started.length, 0);
  });

  test('stops the boot command still waiting for the device before it fails when its emulator process exits before booting', { timeout: 10000 }, async () => {
    const { dependencies } = machine({ exits: Promise.resolve(1) });
    const run = dependencies.runProcess;
    let waitSignal;
    dependencies.runProcess = (command, args, options) => {
      if (!args.includes('wait-for-device')) return run(command, args, options);
      waitSignal = options?.signal;
      // Like a real child process, the wait ends only when its signal aborts it.
      return new Promise(() => {});
    };
    await assert.rejects(withEmulator(neverRun, dependencies), /exit/i);
    assert.ok(waitSignal, 'the wait for the device must be given a signal to stop it with');
    assert.equal(waitSignal.aborted, true);
  });

  test('fails at once, naming the exit, without running the command when its emulator process exits before booting', { timeout: 10000 }, async () => {
    // The wait for the device never ends, as when the emulator died: only the process's exit can end the wait.
    const { dependencies, state } = machine({ exits: Promise.resolve(1) });
    const run = dependencies.runProcess;
    dependencies.runProcess = (command, args, options) => (args.includes('wait-for-device') ? new Promise(() => {}) : run(command, args, options));
    await assert.rejects(withEmulator(neverRun, dependencies), /exit/i);
    assert.equal(state.stopped, 1);
  });
});

describe('the real emulator check on this machine (integration)', () => {
  test('answers with a boolean and a reason, installing and starting nothing', async () => {
    const result = await emulatorSupport();
    assert.equal(typeof result.available, 'boolean');
    assert.equal(typeof result.reason, 'string');
    assert.ok(result.reason.length > 0);
  });
});

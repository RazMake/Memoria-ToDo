import assert from 'node:assert/strict';
import { describe, test } from 'node:test';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, readFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { installAndroidDependencies, runProcess } from './android-dependencies.mjs';
import { platformOf } from './release-platforms.mjs';

const interrupted = 'installer.targets(19,3): error XAIAD7024: System.Net.Http.HttpIOException: The response ended prematurely. (ResponseEnded)\n';
const failure = (text = interrupted, exitCode = 1, stream = 'onStdout') => ({ text, exitCode, stream });

function fixture(outcomes) {
  const calls = [], waits = [], logs = [], stdout = [], stderr = [];
  return {
    calls, waits, logs, stdout, stderr,
    ports: {
      async run(file, args, output) {
        calls.push({ file, args });
        const outcome = outcomes[calls.length - 1];
        assert.ok(outcome, 'the installer must not exceed the allowed attempts');
        if (outcome.error) throw outcome.error;
        for (const [stream, text] of outcome.chunks ?? [[outcome.stream ?? 'onStdout', outcome.text ?? '']]) {
          output[stream](text);
        }
        return { exitCode: outcome.exitCode ?? 0, signal: outcome.signal ?? null };
      },
      wait: async ms => { waits.push(ms); },
      log: (level, message) => { logs.push({ level, message }); },
      stdout: text => { stdout.push(text); },
      stderr: text => { stderr.push(text); },
    },
  };
}

describe('Android dependency installation (unit)', { timeout: 120000 }, () => {
  test('installs the configured Android project and accepts its SDK licenses without waiting on success', async () => {
    const setup = fixture([{}]);
    assert.equal(await installAndroidDependencies([], setup.ports), 0);
    assert.deepEqual(setup.calls, [{
      file: 'dotnet',
      args: ['build', platformOf('android').roots[0], '-t:InstallAndroidDependencies', '-p:AcceptAndroidSDKLicenses=True'],
    }]);
    assert.deepEqual(setup.waits, []);
    assert.ok(setup.logs.some(entry => entry.level === 'Information'));
    assert.ok(!setup.logs.some(entry => entry.level === 'Error'));
  });

  test('passes private SDK and JDK directories as separate arguments even when their paths contain spaces', async () => {
    const setup = fixture([{}]);
    await installAndroidDependencies(['--sdk', 'private sdk', '--jdk', 'private jdk'], setup.ports);
    assert.ok(setup.calls[0].args.includes('-p:AndroidSdkDirectory=private sdk'));
    assert.ok(setup.calls[0].args.includes('-p:JavaSdkDirectory=private jdk'));
  });

  test('never retries a successful installer even when its output mentions an interrupted download', async () => {
    const setup = fixture([failure(interrupted, 0)]);
    assert.equal(await installAndroidDependencies([], setup.ports), 0);
    assert.equal(setup.calls.length, 1);
    assert.deepEqual(setup.waits, []);
  });

  for (const [name, args] of [
    ['unknown options', ['--attempts', '10']],
    ['missing paths', ['--sdk']],
    ['an option in place of a path', ['--sdk', '--jdk', 'jdk']],
    ['blank paths', ['--jdk', '  ']],
    ['duplicate options', ['--sdk', 'first', '--sdk', 'second']],
  ]) {
    test(`rejects ${name} before starting the installer`, async () => {
      const setup = fixture([]);
      await assert.rejects(installAndroidDependencies(args, setup.ports), /usage/i);
      assert.deepEqual(setup.calls, []);
      assert.deepEqual(setup.waits, []);
    });
  }

  for (const stream of ['onStdout', 'onStderr']) {
    test(`recovers from an interrupted download reported on ${stream} after waiting five seconds`, async () => {
      const setup = fixture([failure(interrupted, 7, stream), {}]);
      assert.equal(await installAndroidDependencies([], setup.ports), 0);
      assert.equal(setup.calls.length, 2);
      assert.deepEqual(setup.waits, [5000]);
      assert.equal(setup.logs.filter(entry => entry.level === 'Warning').length, 1);
      assert.ok(!setup.logs.some(entry => entry.level === 'Error'));
      assert.equal(setup[stream === 'onStdout' ? 'stdout' : 'stderr'].join(''), interrupted);
    });
  }

  test('allows recovery on the third attempt after five and fifteen second waits', async () => {
    const setup = fixture([failure(), failure(), {}]);
    assert.equal(await installAndroidDependencies([], setup.ports), 0);
    assert.equal(setup.calls.length, 3);
    assert.deepEqual(setup.waits, [5000, 15000]);
  });

  test('stops after three interrupted downloads and preserves the last failure code', async () => {
    const setup = fixture([failure(interrupted, 7), failure(interrupted, 8), failure(interrupted, 9)]);
    assert.equal(await installAndroidDependencies([], setup.ports), 9);
    assert.equal(setup.calls.length, 3);
    assert.deepEqual(setup.waits, [5000, 15000]);
    assert.equal(setup.logs.filter(entry => entry.level === 'Warning').length, 2);
    assert.equal(setup.logs.filter(entry => entry.level === 'Error').length, 1);
  });

  for (const [reason, text] of [
    ['a license failure', 'error XAIAD7000: AcceptAndroidSDKLicenses is required.\n'],
    ['a different HTTP failure', 'error XAIAD7024: System.Net.Http.HttpIOException: InvalidResponse\n'],
    ['a non-installer HTTP failure', 'error OTHER7024: HttpIOException ResponseEnded\n'],
    ['a non-error mention of the exception', 'HttpIOException ResponseEnded\n'],
    ['exception names on different lines', 'error XAIAD7024: HttpIOException\nResponseEnded\n'],
  ]) {
    test(`does not retry ${reason}`, async () => {
      const setup = fixture([failure(text, 23)]);
      assert.equal(await installAndroidDependencies([], setup.ports), 23);
      assert.equal(setup.calls.length, 1);
      assert.deepEqual(setup.waits, []);
      assert.equal(setup.logs.filter(entry => entry.level === 'Error').length, 1);
    });
  }

  test('recognizes interrupted errors across output chunks while forwarding both streams unchanged', async () => {
    const setup = fixture([{
      exitCode: 1,
      chunks: [['onStdout', 'progress\nerror XAI'], ['onStderr', 'warning\n'],
        ['onStdout', 'AD7024: HttpIOEx'], ['onStdout', 'ception: Response'], ['onStdout', 'Ended']],
    }, {}]);
    assert.equal(await installAndroidDependencies([], setup.ports), 0);
    assert.deepEqual(setup.waits, [5000]);
    assert.equal(setup.stdout.join(''), 'progress\nerror XAIAD7024: HttpIOException: ResponseEnded');
    assert.equal(setup.stderr.join(''), 'warning\n');
  });

  test('does not combine exception names from different output streams', async () => {
    const setup = fixture([{ exitCode: 24, chunks: [['onStdout', 'error XAIAD7024: HttpIOException'], ['onStderr', 'ResponseEnded']] }]);
    assert.equal(await installAndroidDependencies([], setup.ports), 24);
    assert.deepEqual(setup.waits, []);
  });

  test('stops immediately when a permanent failure follows an interrupted download', async () => {
    const setup = fixture([failure(), failure('error XAIAD7000: invalid configuration\n', 25)]);
    assert.equal(await installAndroidDependencies([], setup.ports), 25);
    assert.equal(setup.calls.length, 2);
    assert.deepEqual(setup.waits, [5000]);
  });

  for (const [reason, outcome, expected] of [
    ['cannot start', { error: new Error('spawn dotnet ENOENT') }, /dotnet ENOENT/],
    ['is terminated', { exitCode: null, signal: 'SIGTERM' }, /SIGTERM/],
  ]) {
    test(`fails explicitly without retrying when the installer ${reason}`, async () => {
      const setup = fixture([outcome]);
      await assert.rejects(installAndroidDependencies([], setup.ports), expected);
      assert.equal(setup.calls.length, 1);
      assert.deepEqual(setup.waits, []);
    });
  }
});

describe('Android dependency process and workflow boundaries (integration)', { timeout: 120000 }, () => {
  test('forwards real process output, preserves split UTF-8 characters and reports its failure code', async () => {
    let stdout = '', stderr = '';
    const result = await runProcess(process.execPath, ['-e', [
      'const text = Buffer.from([0xe2, 0x82, 0xac]);',
      'process.stdout.write(text.subarray(0, 1));',
      'setImmediate(() => { process.stdout.write(text.subarray(1)); process.stderr.write("diagnostic"); process.exitCode = 23; });',
    ].join('\n')], { onStdout: text => { stdout += text; }, onStderr: text => { stderr += text; } });
    assert.equal(stdout, '\u20ac');
    assert.equal(stderr, 'diagnostic');
    assert.deepEqual(result, { exitCode: 23, signal: null });
  });

  test('reports an executable that cannot start', async () => {
    await assert.rejects(runProcess('memoria-nonexistent-android-installer', [], { onStdout() {}, onStderr() {} }),
      /memoria-nonexistent-android-installer/);
  });

  test('rejects invalid command-line arguments without installing dependencies', () => {
    const result = spawnSync(process.execPath, [fileURLToPath(new URL('./android-dependencies.mjs', import.meta.url)), '--unexpected'],
      { encoding: 'utf8', timeout: 10000 });
    assert.equal(result.error, undefined);
    assert.equal(result.status, 1);
    assert.match(result.stderr, /usage/i);
  });

  test('logs a startup failure once at the command-line boundary and exits unsuccessfully', () => {
    const directory = mkdtempSync(join(tmpdir(), 'memoria-installer-startup-'));
    try {
      const env = Object.fromEntries(Object.entries(process.env).filter(([key]) => key.toUpperCase() !== 'PATH'));
      env.PATH = directory;
      const result = spawnSync(process.execPath, [fileURLToPath(new URL('./android-dependencies.mjs', import.meta.url))],
        { cwd: directory, env, encoding: 'utf8', timeout: 10000 });
      assert.equal(result.error, undefined);
      assert.equal(result.status, 1);
      assert.equal((`${result.stdout}\n${result.stderr}`.match(/ENOENT/g) ?? []).length, 1);
      assert.equal((result.stderr.match(/\[Error\]/g) ?? []).length, 1);
    } finally {
      rmSync(directory, { recursive: true, force: true });
    }
  });

  for (const file of ['build.yml', 'android-tests.yml', 'android-release.yml']) {
    test(`${file} uses the shared dependency installer instead of an unprotected download`, () => {
      const workflow = readFileSync(new URL(`../.github/workflows/${file}`, import.meta.url), 'utf8');
      assert.match(workflow, /node \.agents\/android-dependencies\.mjs/);
      assert.doesNotMatch(workflow, /-t:InstallAndroidDependencies/);
      if (file === 'android-release.yml') {
        assert.ok(workflow.indexOf('node .agents/android-dependencies.mjs') < workflow.indexOf('dotnet publish'));
      }
    });
  }

  test('local setup uses the same installer as the workflows', () => {
    const readme = readFileSync(new URL('../README.md', import.meta.url), 'utf8');
    assert.match(readme, /node \.agents\\android-dependencies\.mjs/);
    assert.doesNotMatch(readme, /-t:InstallAndroidDependencies/);
  });
});

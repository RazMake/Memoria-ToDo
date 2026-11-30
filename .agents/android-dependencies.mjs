import { spawn } from 'node:child_process';
import { setTimeout as sleep } from 'node:timers/promises';
import { pathToFileURL } from 'node:url';
import { messageOf } from './github-runs.mjs';
import { platformOf } from './release-platforms.mjs';

const retryDelays = [5000, 15000];
const usage = 'usage: android-dependencies.mjs [--sdk <directory>] [--jdk <directory>]';
const directoryProperties = new Map([['--sdk', 'AndroidSdkDirectory'], ['--jdk', 'JavaSdkDirectory']]);

function installArguments(args) {
  const command = ['build', platformOf('android').roots[0], '-t:InstallAndroidDependencies', '-p:AcceptAndroidSDKLicenses=True'];
  const seen = new Set();
  for (let index = 0; index < args.length; index += 2) {
    const option = args[index], value = args[index + 1];
    if (!directoryProperties.has(option) || seen.has(option) || !value?.trim() || value.startsWith('--')) throw new Error(usage);
    seen.add(option);
    command.push(`-p:${directoryProperties.get(option)}=${value}`);
  }
  return command;
}

function interruptedDownload() {
  const markers = [/\berror XAIAD\d+\b/i, /\bHttpIOException\b/, /\bResponseEnded\b/];
  let tail = '', seen = markers.map(() => false), interrupted = false;
  return {
    get interrupted() { return interrupted; },
    write(chunk) {
      for (const [index, part] of chunk.split(/[\r\n]/).entries()) {
        if (index > 0) { tail = ''; seen = markers.map(() => false); }
        const text = tail + part;
        seen = markers.map((marker, markerIndex) => seen[markerIndex] || marker.test(text));
        if (seen.every(Boolean)) interrupted = true;
        // Retain split markers, not the installer's potentially large output.
        tail = text.slice(-64);
      }
    },
  };
}

export async function installAndroidDependencies(args, {
  run = runProcess, wait = sleep,
  log = (level, message) => process.stdout.write(`[${level}] ${message}\n`),
  stdout = text => process.stdout.write(text), stderr = text => process.stderr.write(text),
} = {}) {
  const command = installArguments(args);
  const attempts = retryDelays.length + 1;
  for (let attempt = 1; attempt <= attempts; attempt++) {
    log('Information', `Installing Android dependencies, attempt ${attempt} of ${attempts}.`);
    const output = interruptedDownload(), errorOutput = interruptedDownload();
    const result = await run('dotnet', command, {
      onStdout(text) { output.write(text); stdout(text); },
      onStderr(text) { errorOutput.write(text); stderr(text); },
    });
    if (result.signal) throw new Error(`Android dependency installer terminated by ${result.signal}.`);
    if (result.exitCode === 0) {
      log('Information', `Android dependencies installed successfully on attempt ${attempt}.`);
      return 0;
    }
    const interrupted = output.interrupted || errorOutput.interrupted;
    log('Debug', `Installer exit code ${result.exitCode}; interrupted HTTP download: ${interrupted}.`);
    if (!interrupted || attempt === attempts) {
      log('Error', `Android dependency installation failed after ${attempt} attempt(s), exit code ${result.exitCode}; ${interrupted ? 'retry limit reached' : 'failure is not retryable'}.`);
      return result.exitCode;
    }
    const delay = retryDelays[attempt - 1];
    log('Warning', `Interrupted Android dependency download; retrying in ${delay / 1000} seconds.`);
    await wait(delay);
  }
}

export function runProcess(file, args, { onStdout, onStderr }) {
  return new Promise((resolve, reject) => {
    const child = spawn(file, args, { stdio: ['ignore', 'pipe', 'pipe'], windowsHide: true });
    child.stdout.setEncoding('utf8').on('data', onStdout);
    child.stderr.setEncoding('utf8').on('data', onStderr);
    child.once('error', error => reject(new Error(`Could not start ${file}: ${error.message}`, { cause: error })));
    child.once('close', (exitCode, signal) => resolve({ exitCode, signal }));
  });
}

if (process.argv[1] && pathToFileURL(process.argv[1]).href === import.meta.url) {
  try {
    process.exitCode = await installAndroidDependencies(process.argv.slice(2));
  } catch (error) {
    process.stderr.write(`[Error] ${messageOf(error)}\n`);
    process.exitCode = 1;
  }
}

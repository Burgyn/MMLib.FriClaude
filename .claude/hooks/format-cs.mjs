#!/usr/bin/env node
// PostToolUse (Edit|Write): whitespace-format the C# file Claude just edited, so formatting never
// reaches review. "Inspection on the spot." Never blocks: a failure here must not break an edit.
import { spawnSync } from 'node:child_process';
import { basename, dirname, extname } from 'node:path';

let raw = '';
process.stdin.on('data', (c) => (raw += c));
process.stdin.on('end', () => {
  try {
    const file = JSON.parse(raw)?.tool_input?.file_path;
    if (!file || extname(file) !== '.cs' || /[\\/](bin|obj)[\\/]/.test(file)) return;
    spawnSync('dotnet', ['format', 'whitespace', dirname(file), '--folder', '--include', basename(file)], {
      stdio: 'ignore',
      timeout: 25_000,
    });
  } catch {
    // formatting is best effort
  }
});

#!/usr/bin/env node
// Stop hook: "the final inspection". Claude may not say "done" while the code it changed does not
// build or its unit tests fail. Done means the checks passed, not that the code looks right.
//
// Runs only when C# or TypeScript files differ from HEAD, so a conversation without code changes
// ends immediately. stop_hook_active guards against a loop: after one refusal the next stop passes.
import { spawnSync } from 'node:child_process';

const run = (cmd, args, cwd) => spawnSync(cmd, args, { cwd, encoding: 'utf8', timeout: 300_000 });
const tail = (text, lines = 40) => (text ?? '').trim().split('\n').slice(-lines).join('\n');

let raw = '';
process.stdin.on('data', (c) => (raw += c));
process.stdin.on('end', () => {
  let input = {};
  try {
    input = JSON.parse(raw);
  } catch {
    return;
  }
  if (input.stop_hook_active) return;

  const root = process.env.CLAUDE_PROJECT_DIR ?? input.cwd ?? process.cwd();
  const changed = run('git', ['status', '--porcelain'], root).stdout ?? '';
  const touchesDotnet = /\.(cs|csproj|props)\s*$/m.test(changed);
  const touchesStorefront = /src\/storefront\/.*\.(ts|html|scss)\s*$/m.test(changed);
  if (!touchesDotnet && !touchesStorefront) return;

  const failures = [];
  if (touchesDotnet) {
    const test = run('dotnet', ['test', '--nologo', '-v', 'q'], root);
    if (test.status !== 0) failures.push(`dotnet test zlyhal:\n${tail(test.stdout + test.stderr)}`);
  }
  if (touchesStorefront) {
    const cwd = `${root}/src/storefront`;
    const lint = run('npm', ['run', '--silent', 'lint'], cwd);
    if (lint.status !== 0) failures.push(`npm run lint zlyhal:\n${tail(lint.stdout + lint.stderr)}`);
    const test = run('npm', ['test', '--silent', '--', '--watch=false'], cwd);
    if (test.status !== 0) failures.push(`npm test zlyhal:\n${tail(test.stdout + test.stderr)}`);
  }
  if (failures.length === 0) return;

  process.stdout.write(JSON.stringify({
    decision: 'block',
    reason: `Ešte to nie je hotové - kontroly nie sú zelené. Oprav príčinu a skús znova.\n\n${failures.join('\n\n')}`,
  }));
});

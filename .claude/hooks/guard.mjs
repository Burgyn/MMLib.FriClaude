#!/usr/bin/env node
// PreToolUse (Bash): "the police". Stops the slips that skip our safety nets before they happen:
//   - skipping git hooks (--no-verify, -n on commit, core.hooksPath override)
//   - force-pushing, or pushing straight to main (everything goes through a pull request)
//   - blanket staging (git add -A / . / --all) that sweeps unrelated local changes into a commit
// It catches slips, it is not a wall against a deliberate bypass.
let raw = '';
process.stdin.on('data', (c) => (raw += c));
process.stdin.on('end', () => {
  let command = '';
  try {
    command = JSON.parse(raw)?.tool_input?.command ?? '';
  } catch {
    return;
  }

  const rules = [
    [/--no-verify\b|\bgit\b[^;&|]*\bcommit\b[^;&|]*\s-n\b|core\.hooksPath/, 'Git hooky sa nepreskakujú. Oprav príčinu, nie kontrolu.'],
    [/\bgit\b[^;&|]*\bpush\b[^;&|]*(--force\b|-f\b|--force-with-lease\b)/, 'Force push je zakázaný. Ak treba prepísať históriu, nech to urobí vývojár.'],
    [/\bgit\b[^;&|]*\bpush\b[^;&|]*\b(origin\s+)?(main|HEAD:main)\b/, 'Do main sa nepushuje priamo. Vytvor branch a pull request.'],
    [/\bgit\b[^;&|]*\badd\b[^;&|]*(\s-A\b|\s--all\b|\s\.(\s|$)|\s-u\b)/, 'Pridávaj súbory menovite, nie celý strom - inak do commitu pribudnú cudzie lokálne zmeny.'],
  ];

  const hit = rules.find(([pattern]) => pattern.test(command));
  if (!hit) return;

  process.stdout.write(JSON.stringify({
    hookSpecificOutput: {
      hookEventName: 'PreToolUse',
      permissionDecision: 'deny',
      permissionDecisionReason: hit[1],
    },
  }));
});

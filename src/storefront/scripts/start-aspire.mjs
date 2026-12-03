// Cross-platform launcher used by Aspire (AddNpmApp / AddJavaScriptApp): `npm run start:aspire`.
// Reads PORT (default 4200) and runs `ng serve` with the /api proxy (see proxy.conf.mjs).
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
import { dirname, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(import.meta.url);
const ngBin = require.resolve('@angular/cli/bin/ng.js', { paths: [root] });

const port = String(Number.parseInt(process.env.PORT ?? '', 10) || 4200);
const args = [ngBin, 'serve', '--port', port, '--proxy-config', 'proxy.conf.mjs', ...process.argv.slice(2)];

const child = spawn(process.execPath, args, { cwd: root, stdio: 'inherit', env: { ...process.env, NG_CLI_ANALYTICS: 'false' } });

for (const signal of ['SIGINT', 'SIGTERM']) {
  process.on(signal, () => child.kill(signal));
}
child.on('exit', (code, signal) => process.exit(signal ? 1 : (code ?? 0)));

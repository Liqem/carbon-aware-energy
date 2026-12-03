// Copies the built Angular app into the API's wwwroot, where the API serves it from.
import { cpSync, existsSync, rmSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const source = fileURLToPath(new URL('../../web/dist/web/browser', import.meta.url));
const target = fileURLToPath(new URL('../../src/CarbonAware.Api/wwwroot', import.meta.url));

if (!existsSync(source)) {
  console.error('The Angular app is not built. Run "npm run build" in web/ first.');
  process.exit(1);
}

rmSync(target, { recursive: true, force: true });
cpSync(source, target, { recursive: true });
console.log(`Copied the built app to ${target}`);

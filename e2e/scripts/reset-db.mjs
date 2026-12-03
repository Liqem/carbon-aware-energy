// Recreates the end-to-end database from scratch, so every run starts from the same empty state.
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { sqlConnection } from '../config.mjs';

const repoRoot = fileURLToPath(new URL('../../', import.meta.url));

function run(args) {
  // The EF tools read the connection string from this variable (see DesignTimeDbContextFactory).
  const env = { ...process.env, CARBONAWARE_SQL: sqlConnection };
  const result = spawnSync('dotnet', args, { cwd: repoRoot, stdio: 'inherit', env });
  if (result.status !== 0) {
    process.exit(result.status ?? 1);
  }
}

run(['tool', 'restore']);
run(['restore', 'src/CarbonAware.Infrastructure']); // the EF tools build the project but do not restore packages
run(['ef', 'database', 'drop', '--force', '--project', 'src/CarbonAware.Infrastructure']);
run(['ef', 'database', 'update', '--project', 'src/CarbonAware.Infrastructure']);

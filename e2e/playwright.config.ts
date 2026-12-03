import { defineConfig } from '@playwright/test';
import { apiPort, ingestKey, sqlConnection, stubPort } from './config.mjs';

// The real stack, end to end: the built Angular app, served by the real API, reading a real SQL Server.
// Only the NESO API is replaced, by a local stub with fixed numbers (see stub/neso-stub.mjs).
export default defineConfig({
  testDir: './tests',
  globalSetup: './global-setup.ts',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: `http://localhost:${apiPort}`,
    // Times are shown in the viewer's zone, so pin it to make assertions the same on every machine.
    timezoneId: 'Europe/London',
    locale: 'en-GB',
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { browserName: 'chromium' } }],
  webServer: [
    {
      command: 'node stub/run.mjs',
      url: `http://localhost:${stubPort}/intensity/2026-01-01T00:00Z/2026-01-01T01:00Z`,
      reuseExistingServer: !process.env.CI,
    },
    {
      command: 'dotnet run --project ../src/CarbonAware.Api --no-launch-profile',
      url: `http://localhost:${apiPort}/health`,
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: {
        ASPNETCORE_URLS: `http://localhost:${apiPort}`,
        ConnectionStrings__Sql: sqlConnection,
        Neso__BaseUrl: `http://localhost:${stubPort}`,
        Ingestion__ApiKey: ingestKey,
      },
    },
  ],
});

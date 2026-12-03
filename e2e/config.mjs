// Settings shared by the Playwright config and the helper scripts.
// Everything can be overridden with an environment variable, which is how CI points at its SQL Server.

export const stubPort = Number(process.env.NESO_STUB_PORT ?? 5100);
export const apiPort = Number(process.env.E2E_API_PORT ?? 5200);

// A separate database, so a test run never touches the one used for local development.
export const sqlConnection =
  process.env.E2E_SQL ??
  'Server=localhost\\SQLEXPRESS;Database=CarbonAwareE2E;Trusted_Connection=True;TrustServerCertificate=True';

// Not a secret: it only exists for the throwaway API started by these tests.
export const ingestKey = 'e2e-only-key';

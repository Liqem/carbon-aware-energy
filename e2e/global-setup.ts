import { request } from '@playwright/test';
import { apiPort, ingestKey } from './config.mjs';

/** Loads the stub's forecasts into SQL Server once, before any test runs, through the real ingest endpoint. */
export default async function globalSetup(): Promise<void> {
  const api = await request.newContext({ baseURL: `http://localhost:${apiPort}` });
  const response = await api.post('/api/ingest', { headers: { 'X-Api-Key': ingestKey } });
  if (!response.ok()) {
    throw new Error(`Ingest failed: ${response.status()} ${await response.text()}`);
  }
  await api.dispose();
}

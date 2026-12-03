import base from './playwright.config';

// Regenerates the README screenshots from the local stack and the NESO stub:
//   npm run screenshots
export default {
  ...base,
  testDir: './screenshots',
  fullyParallel: false,
  workers: 1,
  retries: 0,
  use: { ...base.use, viewport: { width: 1200, height: 800 }, deviceScaleFactor: 1 },
};

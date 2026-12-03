import base from './playwright.config';

// Page-load measurements are slow and noisy, so they run separately from the functional tests:
//   npm run perf
export default {
  ...base,
  testDir: './perf',
  fullyParallel: false,
  workers: 1,
  timeout: 180_000,
  retries: 0,
};

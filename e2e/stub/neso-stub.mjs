// A tiny stand-in for the NESO Carbon Intensity API, used only by the end-to-end tests.
//
// Why a stub: the live API changes every half hour, so a test could not say what number to expect,
// and a test run should not depend on a third party being up. The numbers here follow fixed rules,
// so the tests can state exactly what the app should show.
//
// Rules (period 0 is the half hour the request starts at):
//   Regional forecast = shape(period) + regionId. The shape is a flat 230 with a dip around periods 20 to 27,
//   and a single lowest period, number 24. So the greenest half hour is 12 hours ahead and the best 2 hour
//   window starts 11 hours ahead.
//   National: every past half hour has forecast 210 and actual 200, so the forecast error is exactly 10 g
//   (5%) whatever time the test runs.
import http from 'node:http';

const HALF_HOUR_MS = 30 * 60 * 1000;
const DIP = { 20: 60, 21: 55, 22: 50, 23: 45, 24: 40, 25: 50, 26: 55, 27: 60 };

export const shape = (period) => DIP[period] ?? 230;
export const regionalValue = (regionId, period) => shape(period) + regionId;

// The provider's bands, so the "index" text is plausible for any value.
export function bandFor(value) {
  if (value < 40) return 'very low';
  if (value < 130) return 'low';
  if (value < 210) return 'moderate';
  if (value < 300) return 'high';
  return 'very high';
}

// "2026-12-03T12:00Z" in, epoch milliseconds out. Returns NaN for anything else.
export function parseStamp(text) {
  return /^\d{4}-\d\d-\d\dT\d\d:\d\dZ$/.test(text) ? Date.parse(text.replace('Z', ':00Z')) : NaN;
}

export function stamp(ms) {
  return new Date(ms).toISOString().slice(0, 16) + 'Z';
}

export function regionalBody(fromMs) {
  const data = [];
  for (let period = 0; period < 97; period++) {
    const start = fromMs + period * HALF_HOUR_MS;
    data.push({
      from: stamp(start),
      to: stamp(start + HALF_HOUR_MS),
      regions: Array.from({ length: 18 }, (_, i) => {
        const regionid = i + 1;
        const forecast = regionalValue(regionid, period);
        return { regionid, intensity: { forecast, index: bandFor(forecast) } };
      }),
    });
  }
  return { data };
}

export function nationalBody(fromMs, toMs) {
  const data = [];
  for (let start = fromMs; start < toMs; start += HALF_HOUR_MS) {
    data.push({
      from: stamp(start),
      to: stamp(start + HALF_HOUR_MS),
      intensity: { forecast: 210, actual: 200, index: 'moderate' },
    });
  }
  return { data };
}

export function route(pathname) {
  const regional = /^\/regional\/intensity\/([^/]+)\/fw48h$/.exec(pathname);
  if (regional) {
    const from = parseStamp(regional[1]);
    return Number.isNaN(from) ? null : regionalBody(from);
  }
  const national = /^\/intensity\/([^/]+)\/([^/]+)$/.exec(pathname);
  if (national) {
    const from = parseStamp(national[1]);
    const to = parseStamp(national[2]);
    return Number.isNaN(from) || Number.isNaN(to) ? null : nationalBody(from, to);
  }
  return null;
}

export function createServer() {
  return http.createServer((req, res) => {
    const body = route(new URL(req.url ?? '/', 'http://localhost').pathname);
    if (body === null) {
      res.writeHead(404, { 'content-type': 'application/json' }).end('{"error":"not found"}');
      return;
    }
    res.writeHead(200, { 'content-type': 'application/json' }).end(JSON.stringify(body));
  });
}

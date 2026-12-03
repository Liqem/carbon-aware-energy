import assert from 'node:assert/strict';
import { test } from 'node:test';
import { bandFor, nationalBody, parseStamp, regionalBody, regionalValue, route, shape, stamp } from './neso-stub.mjs';

const FROM = Date.parse('2026-12-03T12:00:00Z');

test('regional body has 97 half-hour periods for 18 regions, like the real API', () => {
  const body = regionalBody(FROM);
  assert.equal(body.data.length, 97);
  assert.equal(body.data[0].regions.length, 18);
  assert.equal(body.data[0].from, '2026-12-03T12:00Z');
  assert.equal(body.data[1].from, '2026-12-03T12:30Z');
});

test('the greenest period is unique and 12 hours ahead, so tests can state it exactly', () => {
  const values = regionalBody(FROM).data.map((p) => p.regions.find((r) => r.regionid === 13).intensity.forecast);
  const lowest = Math.min(...values);
  assert.equal(values.filter((v) => v === lowest).length, 1);
  assert.equal(values.indexOf(lowest), 24);
  assert.equal(lowest, shape(24) + 13);
});

test('regions differ from each other', () => {
  assert.notEqual(regionalValue(13, 0), regionalValue(5, 0));
});

test('national periods carry a forecast of 210 and an actual of 200', () => {
  const body = nationalBody(FROM, FROM + 3 * 30 * 60 * 1000);
  assert.equal(body.data.length, 3);
  assert.deepEqual(body.data[0].intensity, { forecast: 210, actual: 200, index: 'moderate' });
});

test('stamp and parseStamp round-trip', () => {
  assert.equal(parseStamp(stamp(FROM)), FROM);
  assert.ok(Number.isNaN(parseStamp('yesterday')));
});

test('bands follow the provider thresholds at their edges', () => {
  assert.equal(bandFor(39), 'very low');
  assert.equal(bandFor(40), 'low');
  assert.equal(bandFor(129), 'low');
  assert.equal(bandFor(130), 'moderate');
  assert.equal(bandFor(209), 'moderate');
  assert.equal(bandFor(210), 'high');
  assert.equal(bandFor(299), 'high');
  assert.equal(bandFor(300), 'very high');
});

test('routes match the paths the API client requests, and nothing else', () => {
  assert.ok(route('/regional/intensity/2026-12-03T12:00Z/fw48h'));
  assert.ok(route('/intensity/2026-11-26T12:00Z/2026-12-03T12:00Z'));
  assert.equal(route('/regional/intensity/not-a-date/fw48h'), null);
  assert.equal(route('/something/else'), null);
});

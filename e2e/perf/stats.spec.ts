import { expect, test } from '@playwright/test';
import { median } from './stats';

test('median picks the middle of an odd list regardless of order', () => {
  expect(median([30, 10, 20])).toBe(20);
});

test('median averages the middle two of an even list', () => {
  expect(median([1, 2, 3, 4])).toBe(2.5);
});

test('median does not change the list it is given', () => {
  const values = [3, 1, 2];
  median(values);
  expect(values).toEqual([3, 1, 2]);
});

test('median of nothing is an error, not a made-up number', () => {
  expect(() => median([])).toThrow();
});

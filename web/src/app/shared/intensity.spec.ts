import { bandClass, deadlineFromNow, formatGrams } from './intensity';

describe('bandClass', () => {
  it.each([
    ['very low', 'band-very-low'],
    ['low', 'band-low'],
    ['moderate', 'band-moderate'],
    ['high', 'band-high'],
    ['very high', 'band-very-high'],
  ])('maps %s to %s', (label, expected) => {
    expect(bandClass(label)).toBe(expected);
  });

  it('is case insensitive and tolerates unknown labels', () => {
    expect(bandClass('Very High')).toBe('band-very-high');
    expect(bandClass('mystery')).toBe('band-unknown');
  });
});

describe('deadlineFromNow', () => {
  it('adds whole hours and returns an ISO string in UTC', () => {
    const now = new Date('2026-12-03T12:00:00Z');

    expect(deadlineFromNow(24, now)).toBe('2026-12-04T12:00:00.000Z');
  });
});

describe('formatGrams', () => {
  it('shows grams below one kilogram', () => {
    expect(formatGrams(400)).toBe('400 g');
    expect(formatGrams(577.5)).toBe('578 g');
  });

  it('switches to kilograms from 1000 g', () => {
    expect(formatGrams(1500)).toBe('1.5 kg');
  });
});

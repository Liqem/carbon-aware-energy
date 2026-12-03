const KNOWN_BANDS = ['very low', 'low', 'moderate', 'high', 'very high'];

/**
 * CSS class for an intensity band label. We use the label the data provider sends rather than our
 * own thresholds, so the colours always agree with the provider's published definitions.
 */
export function bandClass(label: string): string {
  const normalised = label.trim().toLowerCase();
  return KNOWN_BANDS.includes(normalised)
    ? `band-${normalised.replace(/\s+/g, '-')}`
    : 'band-unknown';
}

/** ISO timestamp for "this many hours from now", in UTC. `now` is a parameter so tests need no fake clock. */
export function deadlineFromNow(hours: number, now: Date = new Date()): string {
  return new Date(now.getTime() + hours * 3_600_000).toISOString();
}

/** Formats grams of CO2 as grams below 1 kg, and kilograms above. */
export function formatGrams(grams: number): string {
  return grams < 1000 ? `${Math.round(grams)} g` : `${(grams / 1000).toFixed(1)} kg`;
}

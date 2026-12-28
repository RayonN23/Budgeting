/** Maps a value to a position on the screen along one direction. */
export interface Scale {
  readonly from: number;
  readonly to: number;
  position(value: number): number;
}

export function scaleBetween(from: number, to: number, start: number, end: number): Scale {
  const range = to - from || 1;
  return { from, to, position: (value) => start + ((value - from) / range) * (end - start) };
}

/**
 * Round values from the lowest to the highest that cover the data. Zero is always one of them, so the height
 * of the line shows how much money there is and not only how much it changes.
 */
export function roundValues(values: readonly number[], count: number): number[] {
  const lowest = Math.min(0, ...values);
  const highest = Math.max(0, ...values);
  const step = roundStep((highest - lowest || 1) / count);
  const first = Math.floor(lowest / step);
  const last = Math.max(first + 1, Math.ceil(highest / step));
  return Array.from({ length: last - first + 1 }, (_, index) => (first + index) * step);
}

// The next larger of 1, 2 or 5 times a power of ten.
function roundStep(step: number): number {
  const power = 10 ** Math.floor(Math.log10(step));
  const size = step / power;
  const round = [1, 2, 5].find((candidate) => size <= candidate) ?? 10;
  return round * power;
}

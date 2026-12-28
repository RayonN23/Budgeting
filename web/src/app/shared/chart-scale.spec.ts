import { roundValues, scaleBetween } from './chart-scale';

describe('the scale of a chart', () => {
  it('starts at zero and ends at or above the highest value', () => {
    expect(roundValues([620, 7300], 4)).toEqual([0, 2000, 4000, 6000, 8000]);
  });

  it('has zero as one of its lines when the data goes below it', () => {
    expect(roundValues([-350, 900], 4)).toEqual([-500, 0, 500, 1000]);
  });

  it('still has two lines when every value is zero', () => {
    expect(roundValues([0, 0], 4).length).toBeGreaterThan(1);
  });

  it('puts one lonely value inside the drawing', () => {
    expect(scaleBetween(5, 5, 0, 100).position(5)).toBe(0);
  });
});

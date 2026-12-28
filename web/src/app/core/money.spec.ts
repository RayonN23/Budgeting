import { formatAmount, formatChange, formatMoney, formatPercent, formatScale, parseNumber } from './money';

describe('money', () => {
  it('writes amounts below zero with a real minus sign', () => {
    expect(formatMoney(-1234.5)).toBe('−$1,234.50');
    expect(formatPercent(-3.44)).toBe('−3.4%');
  });

  it('says which way money goes', () => {
    expect([20, -20, 0].map(formatChange)).toEqual(['+$20.00', '−$20.00', '$0.00']);
  });

  it('keeps the scale of a chart short', () => {
    expect([0, 800, 9000, 120_000, 1_200_000, -20_000].map(formatScale)).toEqual([
      '$0',
      '$800',
      '$9,000',
      '$120k',
      '$1.2M',
      '−$20k',
    ]);
  });

  it('fills in cents only when there are any', () => {
    expect([1250, 84.1, 36.4215].map(formatAmount)).toEqual(['1,250', '84.10', '36.4215']);
  });

  it.each([
    ['1,234.50', 1234.5],
    ['$20', 20],
    ['20 $', 20],
    ['.5', 0.5],
    ['-12', -12],
    ['−12', -12],
    ['0', 0],
  ])('reads %s', (text, expected) => {
    expect(parseNumber(text)).toBe(expected);
  });

  it('tells an empty box from text that is no number', () => {
    expect(parseNumber('  ')).toBeNull();
    expect(['abc', '1.2.3', '12-', '1e5', '.'].map(parseNumber)).toEqual([
      undefined,
      undefined,
      undefined,
      undefined,
      undefined,
    ]);
  });
});

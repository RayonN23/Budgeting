import { addMonths, daysBetween, formatDay, isMonth, toDate, toDay, today } from './dates';

describe('dates', () => {
  beforeEach(() => vi.useFakeTimers({ now: new Date(2026, 11, 28, 23, 30) }));
  afterEach(() => vi.useRealTimers());

  it('goes by the day where the user is, late in the evening too', () => {
    expect(today()).toBe('2026-12-28');
    expect(toDay(toDate('2026-03-01'))).toBe('2026-03-01');
  });

  it('counts whole days across a clock change', () => {
    expect(daysBetween('2026-03-07', '2026-03-09')).toBe(2);
    expect(daysBetween('2026-10-31', '2026-11-02')).toBe(2);
  });

  it('leaves the year out when nobody would wonder', () => {
    expect(['2026-01-05', '2027-01-07', '2025-12-31', '2027-10-24'].map(formatDay)).toEqual([
      'Jan 5',
      'Jan 7',
      'Dec 31, 2025',
      'Oct 24, 2027',
    ]);
  });

  it('steps from month to month over the end of a year', () => {
    expect(addMonths('2026-12', 1)).toBe('2027-01');
    expect(addMonths('2026-01', -1)).toBe('2025-12');
  });

  it('accepts only a real month from the address', () => {
    expect(['2026-12', '2026-13', '2026-1', '', undefined].map(isMonth)).toEqual([true, false, false, false, false]);
  });
});

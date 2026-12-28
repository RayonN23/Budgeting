// The API sends dates as yyyy-MM-dd. They are days, not moments, so they are read as local midnight:
// new Date('2026-03-01') would be UTC midnight, which is still February in Toronto.

const DAY_LENGTH = 24 * 60 * 60 * 1000;
const CLOSE_DAYS = 180;

const SHORT = new Intl.DateTimeFormat('en-CA', { month: 'short', day: 'numeric' });
const SHORT_WITH_YEAR = new Intl.DateTimeFormat('en-CA', { month: 'short', day: 'numeric', year: 'numeric' });
const WEEKDAY = new Intl.DateTimeFormat('en-CA', { weekday: 'short', month: 'short', day: 'numeric' });
const LONG = new Intl.DateTimeFormat('en-CA', { weekday: 'long', month: 'long', day: 'numeric' });
const MONTH = new Intl.DateTimeFormat('en-CA', { month: 'long', year: 'numeric' });

export function toDate(day: string): Date {
  const [year = 0, month = 1, date = 1] = day.split('-').map(Number);
  return new Date(year, month - 1, date);
}

export function toDay(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function today(): string {
  return toDay(new Date());
}

/** Rounded, because a day is 23 or 25 hours long when the clocks change. */
export function daysBetween(from: string, to: string): number {
  return Math.round((toDate(to).getTime() - toDate(from).getTime()) / DAY_LENGTH);
}

/** Mar 5. A day in another year has the year too, unless it is close enough that nobody would wonder. */
export function formatDay(day: string): string {
  const date = toDate(day);
  const isThisYear = date.getFullYear() === new Date().getFullYear();
  const isClose = Math.abs(daysBetween(today(), day)) < CLOSE_DAYS;
  return (isThisYear || isClose ? SHORT : SHORT_WITH_YEAR).format(date);
}

/** Fri, Mar 20 */
export function formatWeekday(day: string): string {
  return WEEKDAY.format(toDate(day));
}

/** Friday, March 20 */
export function formatLongDay(day: string): string {
  return LONG.format(toDate(day));
}

/** March 2026, from 2026-03 */
export function formatMonth(month: string): string {
  return MONTH.format(toDate(`${month}-01`));
}

/** Whether text from the address names a month, such as 2026-03. */
export function isMonth(text: string | undefined): text is string {
  return /^\d{4}-(0[1-9]|1[0-2])$/.test(text ?? '');
}

export function monthOf(day: string): string {
  return day.slice(0, 7);
}

export function addMonths(month: string, count: number): string {
  const date = toDate(`${month}-01`);
  date.setMonth(date.getMonth() + count);
  return monthOf(toDay(date));
}

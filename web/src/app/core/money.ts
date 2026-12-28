const CENTS = new Intl.NumberFormat('en-CA', { style: 'currency', currency: 'CAD' });
const DOLLARS = new Intl.NumberFormat('en-CA', {
  style: 'currency',
  currency: 'CAD',
  maximumFractionDigits: 0,
});
const NUMBER = new Intl.NumberFormat('en-CA', { maximumFractionDigits: 6 });
const AMOUNT = new Intl.NumberFormat('en-CA', { minimumFractionDigits: 2, maximumFractionDigits: 6 });

const PERCENT = new Intl.NumberFormat('en-CA', { minimumFractionDigits: 1, maximumFractionDigits: 1 });

const THOUSAND = 1_000;
const MILLION = 1_000_000;

const MINUS = '\u2212';

/** $1,234.50, or \u2212$1,234.50 below zero. */
export function formatMoney(amount: number): string {
  return withRealMinus(CENTS.format(amount));
}

/** $1,235. For estimates, where cents would claim more than anyone knows. */
export function formatDollars(amount: number): string {
  return withRealMinus(DOLLARS.format(amount));
}

/** Says which way the money goes: +$20.00 or \u2212$20.00. */
export function formatChange(amount: number): string {
  return amount > 0 ? `+${formatMoney(amount)}` : formatMoney(amount);
}

/** $800, $120k or $1.2M, for the scale beside a chart. */
export function formatScale(amount: number): string {
  if (Math.abs(amount) >= MILLION) {
    return withRealMinus(`${DOLLARS.formatToParts(0)[0]?.value}${NUMBER.format(amount / MILLION)}M`);
  }
  if (Math.abs(amount) >= 10 * THOUSAND) {
    return `${formatDollars(amount / THOUSAND)}k`;
  }
  return formatDollars(amount);
}

export function formatNumber(value: number): string {
  return withRealMinus(NUMBER.format(value));
}

/** 12.3%, from 12.3 */
export function formatPercent(percent: number): string {
  return `${withRealMinus(PERCENT.format(percent))}%`;
}

/** The text of an amount in a form: 1,250 or 84.10. */
export function formatAmount(value: number): string {
  return withRealMinus((Number.isInteger(value) ? NUMBER : AMOUNT).format(value));
}

/**
 * Reads what people type or paste, such as 1,234.50, $20 or 20 $. Null means the text is empty, and
 * undefined means that it isn't a number.
 */
export function parseNumber(text: string): number | null | undefined {
  const plain = text.replace(/[\s,$]/g, '').replace(MINUS, '-');
  if (plain === '') {
    return null;
  }
  return /^-?(\d+\.?\d*|\.\d+)$/.test(plain) ? Number(plain) : undefined;
}

// A hyphen sits lower and shorter than the digits beside it.
function withRealMinus(text: string): string {
  return text.replace('-', MINUS);
}

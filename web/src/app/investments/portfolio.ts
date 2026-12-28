import { Account, Holding } from '../core/api-types';

export interface AccountHoldings {
  readonly account: Account;
  readonly holdings: readonly Holding[];
}

export interface Share {
  readonly name: string;
  readonly value: number;
  readonly percent: number;
}

export interface Growth {
  readonly value: number;
  readonly cost: number;
  readonly gain: number;
  /** Null when nothing was paid, as with shares that were a gift. */
  readonly percent: number | null;
}

const CASH = 'Cash not invested';

export function byAccount(accounts: readonly Account[], holdings: readonly Holding[]): AccountHoldings[] {
  return accounts.map((account) => ({
    account,
    holdings: holdings.filter((holding) => holding.accountId === account.id),
  }));
}

export function growthOf(holdings: readonly Holding[]): Growth {
  const value = holdings.reduce((total, holding) => total + holding.value, 0);
  const cost = holdings.reduce((total, holding) => total + holding.bookCost, 0);
  return { value, cost, gain: value - cost, percent: percentOf(value - cost, cost) };
}

/** What each fund or share is of the whole, counted once even when several accounts hold it. */
export function sharesOf(accounts: readonly Account[], holdings: readonly Holding[]): Share[] {
  const values = new Map<string, number>();
  for (const { symbol, value } of holdings) {
    values.set(symbol, (values.get(symbol) ?? 0) + value);
  }
  const cash = accounts.reduce((sum, account) => sum + account.cash, 0);
  const all = cash > 0 ? [...values, [CASH, cash] as const] : [...values];
  const total = all.reduce((sum, [, value]) => sum + value, 0);
  return all
    .map(([name, value]) => ({ name, value, percent: percentOf(value, total) ?? 0 }))
    .sort((a, b) => b.value - a.value);
}

export function percentOf(part: number, whole: number): number | null {
  return whole > 0 ? (part / whole) * 100 : null;
}

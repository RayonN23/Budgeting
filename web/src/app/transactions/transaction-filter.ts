import { EntryKind, Transaction } from '../core/api-types';

export interface TransactionFilter {
  readonly text: string;
  readonly kind: string;
  readonly category: string;
  readonly account: string;
}

export interface Totals {
  readonly income: number;
  readonly spent: number;
}

export function matches(entry: Transaction, filter: TransactionFilter): boolean {
  const text = filter.text.trim().toLowerCase();
  return (
    (!text || entry.description.toLowerCase().includes(text)) &&
    (!filter.kind || entry.kind === filter.kind) &&
    (!filter.category || entry.category === filter.category) &&
    (!filter.account || entry.accountId === filter.account || entry.toAccountId === filter.account)
  );
}

/** Transfers are in neither total: the money is still the user's. */
export function totalsOf(entries: readonly Transaction[]): Totals {
  const sum = (kind: EntryKind) =>
    entries.filter((entry) => entry.kind === kind).reduce((total, entry) => total + entry.amount, 0);
  return { income: sum('income'), spent: sum('expense') };
}

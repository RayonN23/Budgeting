import { AccountKind, Cadence, EntryKind, RegisteredPlan } from './api-types';

export const ENTRY_KINDS: Readonly<Record<EntryKind, string>> = {
  expense: 'Expense',
  income: 'Income',
  transfer: 'Transfer',
};

export const CADENCES: Readonly<Record<Cadence, string>> = {
  weekly: 'Every week',
  biweekly: 'Every two weeks',
  twiceAMonth: 'Twice a month',
  monthly: 'Every month',
  quarterly: 'Every three months',
  yearly: 'Every year',
};

export const ACCOUNT_KINDS: Readonly<Record<AccountKind, string>> = {
  chequing: 'Chequing',
  savings: 'Savings',
  creditCard: 'Credit card',
  investment: 'Investments',
};

export const PLANS: Readonly<Record<RegisteredPlan, string>> = {
  none: 'Not registered',
  tfsa: 'TFSA',
  rrsp: 'RRSP',
  fhsa: 'FHSA',
};

/** The choices of a select, in the order they are written above. */
export function choicesOf<T extends string>(labels: Readonly<Record<T, string>>): { value: T; label: string }[] {
  return (Object.keys(labels) as T[]).map((value) => ({ value, label: labels[value] }));
}

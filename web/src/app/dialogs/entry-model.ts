import { Cadence, EntryKind, RecurringInput, RecurringItem, Transaction, TransactionInput } from '../core/api-types';

export type Repeats = Cadence | 'never';

/** What the entry form holds. A select can't hold null, so an empty string stands for nothing chosen. */
export interface EntryModel {
  kind: EntryKind;
  amount: number | null;
  name: string;
  category: string;
  accountId: string;
  toAccountId: string;
  date: string;
  repeats: Repeats;
  secondDay: string;
  endDate: string;
}

export function modelOfTransaction(entry: Transaction): EntryModel {
  return {
    kind: entry.kind,
    amount: entry.amount,
    name: entry.description,
    category: entry.category,
    accountId: entry.accountId ?? '',
    toAccountId: entry.toAccountId ?? '',
    date: entry.date,
    repeats: 'never',
    secondDay: '',
    endDate: '',
  };
}

export function modelOfRecurring(item: RecurringItem, today: string): EntryModel {
  return {
    kind: item.kind,
    amount: item.amount,
    name: item.name,
    category: item.category,
    accountId: item.accountId ?? '',
    toAccountId: item.toAccountId ?? '',
    date: item.nextDate ?? today,
    repeats: item.cadence,
    secondDay: item.secondDay === null ? '' : String(item.secondDay),
    endDate: item.endDate ?? '',
  };
}

export function toTransaction(model: EntryModel): TransactionInput {
  return {
    date: model.date,
    description: model.name,
    amount: model.amount ?? 0,
    kind: model.kind,
    ...categoryAndAccounts(model),
  };
}

export function toRecurring(model: EntryModel, cadence: Cadence): RecurringInput {
  return {
    name: model.name,
    amount: model.amount ?? 0,
    kind: model.kind,
    cadence,
    nextDate: model.date,
    endDate: model.endDate || null,
    secondDay: model.secondDay === '' ? null : Number(model.secondDay),
    ...categoryAndAccounts(model),
  };
}

function categoryAndAccounts(model: EntryModel): Pick<TransactionInput, 'category' | 'accountId' | 'toAccountId'> {
  const isTransfer = model.kind === 'transfer';
  return {
    category: isTransfer ? null : model.category || null,
    accountId: model.accountId || null,
    toAccountId: isTransfer ? model.toAccountId || null : null,
  };
}

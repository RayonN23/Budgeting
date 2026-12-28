import { Transaction } from '../core/api-types';
import { matches, totalsOf, TransactionFilter } from './transaction-filter';

const EVERYTHING: TransactionFilter = { text: '', kind: '', category: '', account: '' };

const LUNCH = entry({ description: 'Pai Northern Thai', amount: 72.88, category: 'Dining', accountId: 'card' });
const PAY = entry({ description: 'Northwind pay', amount: 2486.4, kind: 'income', category: 'Salary' });
const SAVED = entry({
  description: 'To Rainy day',
  amount: 200,
  kind: 'transfer',
  category: 'Transfer',
  toAccountId: 'savings',
});

describe('filtering transactions', () => {
  it('shows everything without a filter', () => {
    expect([LUNCH, PAY, SAVED].every((each) => matches(each, EVERYTHING))).toBe(true);
  });

  it('finds words however they are written', () => {
    expect(found({ text: ' northern THAI ' })).toEqual([LUNCH]);
  });

  it('finds a transfer under both of its accounts', () => {
    expect(found({ account: 'savings' })).toEqual([SAVED]);
    expect(found({ account: 'chequing' })).toEqual([PAY, SAVED]);
  });

  it('needs every filter to fit', () => {
    expect(found({ category: 'Dining', account: 'chequing' })).toEqual([]);
  });

  it('counts a transfer as neither income nor spending', () => {
    expect(totalsOf([LUNCH, PAY, SAVED])).toEqual({ income: 2486.4, spent: 72.88 });
  });

  function found(filter: Partial<TransactionFilter>): Transaction[] {
    return [LUNCH, PAY, SAVED].filter((each) => matches(each, { ...EVERYTHING, ...filter }));
  }
});

function entry(values: Partial<Transaction>): Transaction {
  return { kind: 'expense', accountId: 'chequing', toAccountId: null, ...values } as Transaction;
}

import { RecurringItem } from '../core/api-types';
import { EntryModel, modelOfRecurring, toRecurring, toTransaction } from './entry-model';

const LUNCH: EntryModel = {
  kind: 'expense',
  amount: 12.5,
  name: 'Lunch',
  category: 'Dining',
  accountId: 'chequing',
  toAccountId: 'savings',
  date: '2026-12-28',
  repeats: 'never',
  secondDay: '',
  endDate: '',
};

describe('what the entry form sends', () => {
  it('leaves out an account that was chosen before the kind changed', () => {
    expect(toTransaction(LUNCH)).toMatchObject({ category: 'Dining', accountId: 'chequing', toAccountId: null });
  });

  it('gives a transfer both accounts and no category', () => {
    const transfer = toTransaction({ ...LUNCH, kind: 'transfer' });

    expect(transfer).toMatchObject({ category: null, accountId: 'chequing', toAccountId: 'savings' });
  });

  it('sends nothing chosen as null', () => {
    const rent = toRecurring({ ...LUNCH, accountId: '', category: '' }, 'monthly');

    expect(rent).toMatchObject({ endDate: null, secondDay: null, accountId: null, category: null });
  });

  it('brings a scheduled item back as it was', () => {
    const { nextDate, ...pay } = toRecurring({ ...LUNCH, secondDay: '31', endDate: '2027-06-30' }, 'twiceAMonth');
    const item = { ...pay, nextDate, id: 'pay', perMonth: 25 } as RecurringItem;

    expect(modelOfRecurring(item, '2026-12-28')).toEqual({
      ...LUNCH,
      toAccountId: '',
      repeats: 'twiceAMonth',
      secondDay: '31',
      endDate: '2027-06-30',
    });
  });
});

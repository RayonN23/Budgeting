import { Account, Holding } from '../core/api-types';
import { growthOf, sharesOf } from './portfolio';

const ACCOUNTS = [
  { id: 'rrsp', cash: 50 },
  { id: 'tfsa', cash: 0 },
] as Account[];
const HOLDINGS = [
  { accountId: 'rrsp', symbol: 'XEQT', value: 600, bookCost: 500 },
  { accountId: 'tfsa', symbol: 'XEQT', value: 200, bookCost: 220 },
  { accountId: 'tfsa', symbol: 'SHOP', value: 150, bookCost: 80 },
] as Holding[];

describe('a portfolio', () => {
  it('counts a fund once when two accounts hold it, with the cash beside it', () => {
    expect(sharesOf(ACCOUNTS, HOLDINGS)).toEqual([
      { name: 'XEQT', value: 800, percent: 80 },
      { name: 'SHOP', value: 150, percent: 15 },
      { name: 'Cash not invested', value: 50, percent: 5 },
    ]);
  });

  it('measures the gain against what was paid', () => {
    expect(growthOf(HOLDINGS)).toEqual({ value: 950, cost: 800, gain: 150, percent: 18.75 });
  });

  it('has no percentage for shares that were a gift', () => {
    expect(growthOf([{ value: 50, bookCost: 0 } as Holding]).percent).toBeNull();
  });
});

import { DueItem, UntilPay } from '../core/api-types';
import { answerFor } from './payday-answer';

const TODAY = '2026-12-28';

describe('the answer at the top of the overview', () => {
  it('says what is left, and what that comes to in a day', () => {
    expect(answerFor(untilPay(626.26, '2027-01-07'), TODAY)).toEqual({
      heading: '$626.26 left until payday',
      detail: 'Payday is Thursday, January 7, in 10 days. That leaves about $63 a day.',
    });
  });

  it('leaves the daily amount out on the day before payday', () => {
    expect(answerFor(untilPay(40, '2026-12-29'), TODAY).detail).toBe('Payday is Tuesday, December 29, tomorrow.');
  });

  it('says how much is missing when the bills come to more', () => {
    expect(answerFor(untilPay(-120.5, '2027-01-07'), TODAY).heading).toBe('$120.50 short before payday');
    expect(answerFor(untilPay(-120.5, null), TODAY).heading).toBe('$120.50 short by Jan 27');
  });

  it('asks for the pay when none is scheduled', () => {
    expect(answerFor(untilPay(1500, null), TODAY)).toEqual({
      heading: '$1,500.00 left through Jan 27',
      detail: 'Add your pay, and this counts down to payday instead.',
    });
  });
});

function untilPay(left: number, payday: string | null): UntilPay {
  const nextPay = payday === null ? null : ({ date: payday, name: 'Pay' } as DueItem);
  return { left, nextPay, through: '2027-01-27' } as UntilPay;
}

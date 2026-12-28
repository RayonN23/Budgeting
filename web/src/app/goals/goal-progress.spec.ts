import { Goal } from '../core/api-types';
import { progressOf } from './goal-progress';

const TODAY = '2026-12-28';

describe('the progress of a goal', () => {
  beforeEach(() => vi.useFakeTimers({ now: new Date(2026, 11, 28) }));
  afterEach(() => vi.useRealTimers());

  it('offers what is missing each month when the transfers are too small', () => {
    const progress = progressOf(goal({ targetDate: '2027-06-16', neededPerMonth: 400, scheduledPerMonth: 150 }), TODAY);

    expect(progress).toEqual({
      text: 'It needs $400.00 a month to be there by Jun 16, and only $150.00 is scheduled',
      missingPerMonth: 250,
    });
  });

  it('is on track when the transfers are enough', () => {
    const progress = progressOf(goal({ targetDate: '2027-06-16', neededPerMonth: 400, scheduledPerMonth: 400 }), TODAY);

    expect(progress.text).toMatch(/^On track/);
    expect(progress.missingPerMonth).toBe(0);
  });

  it('does not ask for a monthly amount by a day that has passed', () => {
    const progress = progressOf(goal({ targetDate: '2026-12-01', neededPerMonth: 2400 }), TODAY);

    expect(progress).toEqual({ text: '$2,400.00 to go, and Dec 1 has passed', missingPerMonth: 0 });
  });

  it('names the finish when there is no date to meet', () => {
    const progress = progressOf(goal({ scheduledPerMonth: 200, finishesOn: '2027-12-28' }), TODAY);

    expect(progress.text).toBe('$200.00 a month gets you there on Dec 28, 2027');
  });

  it('says so when it is all there', () => {
    expect(progressOf(goal({ saved: 3200 }), TODAY).text).toBe('You have saved all of it');
  });
});

function goal(values: Partial<Goal>): Goal {
  return {
    targetAmount: 3200,
    saved: 800,
    targetDate: null,
    neededPerMonth: null,
    scheduledPerMonth: null,
    finishesOn: null,
    ...values,
  } as Goal;
}

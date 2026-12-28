import { UntilPay } from '../core/api-types';
import { daysBetween, formatDay, formatLongDay } from '../core/dates';
import { formatDollars, formatMoney } from '../core/money';

/** The first thing the overview says: what is left, and what that means. */
export interface PaydayAnswer {
  readonly heading: string;
  readonly detail: string;
}

export function answerFor(untilPay: UntilPay, today: string): PaydayAnswer {
  return untilPay.nextPay
    ? untilPayday(untilPay, daysBetween(today, untilPay.nextPay.date), untilPay.nextPay.date)
    : withoutPayday(untilPay);
}

function untilPayday({ left }: UntilPay, days: number, payday: string): PaydayAnswer {
  const when = `Payday is ${formatLongDay(payday)}, ${days === 1 ? 'tomorrow' : `in ${days} days`}.`;
  if (left < 0) {
    return {
      heading: `${formatMoney(-left)} short before payday`,
      detail: `${when} The bills due before then come to more than you have for them.`,
    };
  }
  return {
    heading: `${formatMoney(left)} left until payday`,
    detail: days === 1 ? when : `${when} That leaves about ${formatDollars(left / days)} a day.`,
  };
}

function withoutPayday({ left, through }: UntilPay): PaydayAnswer {
  const end = formatDay(through);
  return left < 0
    ? {
        heading: `${formatMoney(-left)} short by ${end}`,
        detail: 'The bills due before then come to more than you have for them.',
      }
    : {
        heading: `${formatMoney(left)} left through ${end}`,
        detail: 'Add your pay, and this counts down to payday instead.',
      };
}

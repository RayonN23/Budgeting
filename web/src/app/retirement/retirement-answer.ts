import { Retirement } from '../core/api-types';
import { formatDollars } from '../core/money';

export interface RetirementAnswer {
  readonly heading: string;
  readonly detail: string;
  readonly isShort: boolean;
}

export function retirementAnswer({ plan, projection }: Retirement): RetirementAnswer {
  if (!plan || !projection) {
    return {
      heading: 'Plan your retirement',
      detail: 'Say when you were born and what you want to spend, and see how long your savings last.',
      isShort: false,
    };
  }
  const savings = `You would have ${formatDollars(projection.atRetirement)} at ${plan.retireAge}`;
  return projection.runsOutAtAge === null
    ? {
        heading: `Your money lasts to ${plan.planToAge}`,
        detail: `${savings}, and you need about ${formatDollars(projection.needed)}.`,
        isShort: false,
      }
    : {
        heading: `Your money runs out at ${projection.runsOutAtAge}`,
        detail: `${savings}, but you need about ${formatDollars(projection.needed)} to reach ${plan.planToAge}.`,
        isShort: true,
      };
}

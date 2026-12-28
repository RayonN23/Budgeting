import { Goal } from '../core/api-types';
import { formatDay } from '../core/dates';
import { formatMoney } from '../core/money';

export interface GoalProgress {
  readonly text: string;
  /** What another transfer each month would have to add to finish on time. Zero when nothing is missing. */
  readonly missingPerMonth: number;
}

/** Says whether a goal will be met, going by the transfers that are scheduled into its account. */
export function progressOf(goal: Goal, today: string): GoalProgress {
  if (goal.saved >= goal.targetAmount) {
    return { text: 'You have saved all of it', missingPerMonth: 0 };
  }
  const left = formatMoney(goal.targetAmount - goal.saved);
  if (goal.targetDate && goal.targetDate < today) {
    return { text: `${left} to go, and ${formatDay(goal.targetDate)} has passed`, missingPerMonth: 0 };
  }
  const { neededPerMonth: needed, scheduledPerMonth: scheduled } = goal;
  if (needed !== null) {
    return towardsDate(goal, needed, scheduled ?? 0);
  }
  if (goal.finishesOn && scheduled) {
    return {
      text: `${formatMoney(scheduled)} a month gets you there on ${formatDay(goal.finishesOn)}`,
      missingPerMonth: 0,
    };
  }
  return { text: `${left} to go`, missingPerMonth: 0 };
}

function towardsDate(goal: Goal, needed: number, scheduled: number): GoalProgress {
  const by = goal.targetDate ? `by ${formatDay(goal.targetDate)}` : 'in time';
  if (scheduled >= needed) {
    return {
      text: `On track: it needs ${formatMoney(needed)} a month ${by}, and ${formatMoney(scheduled)} is scheduled`,
      missingPerMonth: 0,
    };
  }
  const missing = scheduled > 0 ? `, and only ${formatMoney(scheduled)} is scheduled` : '';
  return {
    text: `It needs ${formatMoney(needed)} a month to be there ${by}${missing}`,
    missingPerMonth: needed - scheduled,
  };
}

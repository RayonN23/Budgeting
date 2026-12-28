import { Component, computed, inject } from '@angular/core';
import { Goal } from '../core/api-types';
import { today } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { liveData } from '../core/live-data';
import { MoneyPipe } from '../shared/money-pipe';
import { Waiting } from '../shared/waiting';
import { progressOf } from './goal-progress';

@Component({
  selector: 'app-goals-page',
  imports: [MoneyPipe, Waiting],
  templateUrl: './goals-page.html',
})
export class GoalsPage {
  protected readonly dialogs = inject(Dialogs);
  protected readonly data = liveData<readonly Goal[]>(() => '/api/goals');

  protected readonly rows = computed(() =>
    (this.data.value() ?? []).map((goal) => ({
      ...goal,
      percent: Math.min(100, Math.max(0, (goal.saved / goal.targetAmount) * 100)),
      progress: progressOf(goal, today()),
    })),
  );

  // Money above one goal's target isn't there for another goal.
  protected readonly saved = computed(() =>
    this.rows().reduce((total, goal) => total + Math.min(goal.saved, goal.targetAmount), 0),
  );

  protected readonly target = computed(() => this.rows().reduce((total, goal) => total + goal.targetAmount, 0));

  protected scheduleTransfer(goal: Goal, amount: number): void {
    this.dialogs.addEntry({
      kind: 'transfer',
      amount,
      name: `For ${goal.name}`,
      toAccountId: goal.accountId ?? '',
      repeats: 'monthly',
    });
  }
}

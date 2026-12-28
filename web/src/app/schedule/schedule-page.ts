import { Component, computed, inject } from '@angular/core';
import { Accounts } from '../core/accounts';
import { EntryKind, RecurringItem } from '../core/api-types';
import { formatDay } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { CADENCES } from '../core/labels';
import { liveData, together } from '../core/live-data';
import { formatMoney } from '../core/money';
import { DayPipe } from '../shared/day-pipe';
import { MoneyPipe } from '../shared/money-pipe';
import { Waiting } from '../shared/waiting';

/** Everything that comes back, and what an average month looks like with all of it. */
@Component({
  selector: 'app-schedule-page',
  imports: [DayPipe, MoneyPipe, Waiting],
  templateUrl: './schedule-page.html',
})
export class SchedulePage {
  protected readonly dialogs = inject(Dialogs);
  private readonly accounts = inject(Accounts);
  protected readonly data = together(
    liveData<readonly RecurringItem[]>(() => '/api/recurring'),
    this.accounts.data,
  );

  protected readonly groups = computed(() => [
    {
      ...this.groupOf('income'),
      name: 'Pay and other income',
      action: 'Add pay',
      empty: 'No pay yet. With it, the overview counts down to payday.',
      add: () => this.dialogs.addPay(),
    },
    {
      ...this.groupOf('expense'),
      name: 'Bills and subscriptions',
      action: 'Add a bill',
      empty: 'No bills yet. Rent, phone, and insurance are good ones to start with.',
      add: () => this.dialogs.addEntry({ kind: 'expense', repeats: 'monthly' }),
    },
    {
      ...this.groupOf('transfer'),
      name: 'Transfers',
      action: 'Add a transfer',
      empty: 'No transfers yet. A transfer on payday is the easiest way to save.',
      add: () => this.dialogs.addEntry({ kind: 'transfer', repeats: 'monthly' }),
    },
  ]);

  /** Money moved into savings and investments. Paying a card moves money too, but it isn't saving. */
  private readonly savedPerMonth = computed(() => {
    const savings = new Set(this.accounts.ofKind('savings', 'investment').map((account) => account.id));
    return totalPerMonth(this.itemsOf('transfer').filter((item) => savings.has(item.toAccountId ?? '')));
  });

  protected readonly left = computed(
    () => totalPerMonth(this.itemsOf('income')) - totalPerMonth(this.itemsOf('expense')) - this.savedPerMonth(),
  );

  protected readonly summary = computed(() => {
    const income = formatMoney(totalPerMonth(this.itemsOf('income')));
    const bills = formatMoney(totalPerMonth(this.itemsOf('expense')));
    const saved = this.savedPerMonth();
    const savings = saved > 0 ? `${formatMoney(saved)} goes to savings` : 'nothing goes to savings yet';
    return `In an average month ${income} comes in, ${bills} goes to bills, and ${savings}.`;
  });

  protected cadenceOf(item: RecurringItem): string {
    return CADENCES[item.cadence];
  }

  protected cadenceAndNext(item: RecurringItem): string {
    const next = item.nextDate ? `next on ${formatDay(item.nextDate)}` : 'ended';
    return `${this.cadenceOf(item)}, ${next}`;
  }

  protected accountOf(item: RecurringItem): string {
    const from = this.accounts.nameOf(item.accountId);
    const to = this.accounts.nameOf(item.toAccountId);
    return from && to ? `${from} to ${to}` : from || to;
  }

  private groupOf(kind: EntryKind) {
    const items = this.itemsOf(kind);
    return { kind, items, perMonth: totalPerMonth(items) };
  }

  private itemsOf(kind: EntryKind): RecurringItem[] {
    return (this.data.value() ?? []).filter((item) => item.kind === kind);
  }
}

function totalPerMonth(items: readonly RecurringItem[]): number {
  return items.reduce((total, item) => total + item.perMonth, 0);
}

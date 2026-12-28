import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Accounts } from '../core/accounts';
import { Retirement } from '../core/api-types';
import { Dialogs } from '../core/dialogs';
import { liveData } from '../core/live-data';
import { formatDollars } from '../core/money';
import { ChoiceGroup } from '../shared/choice-group';
import { ChartMark, ChartPoint, ChartTick, LineChart } from '../shared/line-chart';
import { MoneyPipe } from '../shared/money-pipe';
import { Waiting } from '../shared/waiting';
import { PlanForm } from './plan-form';
import { retirementAnswer } from './retirement-answer';

const VIEWS = [
  { value: 'chart', label: 'Chart' },
  { value: 'table', label: 'Table' },
] as const;

const YEARS_BETWEEN_TICKS = 10;

// Nearer to the retirement age than this, two labels would run into each other on a phone.
const CLOSEST_TICK = 5;

@Component({
  selector: 'app-retirement-page',
  imports: [ChoiceGroup, LineChart, MoneyPipe, PlanForm, RouterLink, Waiting],
  templateUrl: './retirement-page.html',
})
export class RetirementPage {
  protected readonly data = liveData<Retirement>(() => '/api/retirement');
  protected readonly views = VIEWS;
  protected readonly view = signal<'chart' | 'table'>('chart');

  protected readonly answer = computed(() => {
    const retirement = this.data.value();
    return retirement && retirementAnswer(retirement);
  });

  protected readonly points = computed(() =>
    this.ages().map(({ age, balance }): ChartPoint => ({
      x: age,
      y: balance,
      title: `At ${age}`,
      value: formatDollars(balance),
      notes: [],
    })),
  );

  protected readonly ticks = computed((): ChartTick[] => {
    const retireAge = this.retireAge();
    const round = this.ages().filter(
      ({ age }) => age % YEARS_BETWEEN_TICKS === 0 && Math.abs(age - retireAge) > CLOSEST_TICK,
    );
    return [...round.map(({ age }) => age), retireAge]
      .sort((a, b) => a - b)
      .map((age) => ({ x: age, label: String(age), isStrong: age === retireAge }));
  });

  protected readonly marks = computed((): ChartMark[] => {
    const point = this.ages().find(({ age }) => age === this.retireAge());
    return point
      ? [{ x: point.age, y: point.balance, label: `${formatDollars(point.balance)} at ${point.age}`, isBad: false }]
      : [];
  });

  /** The years of living off the savings. */
  protected readonly band = computed(() => {
    const last = this.ages().at(-1);
    return last ? { from: this.retireAge(), to: last.age } : null;
  });

  /** What saving has to go up by for the money to last. Null when it lasts already, or retirement has begun. */
  protected readonly missingPerMonth = computed(() => {
    const retirement = this.data.value();
    const needed = retirement?.projection?.contributionNeeded;
    if (!needed || retirement?.projection?.runsOutAtAge === null) {
      return null;
    }
    return needed - (retirement?.plan?.monthlyContribution ?? retirement?.scheduledPerMonth ?? 0);
  });

  private readonly accounts = inject(Accounts);
  private readonly dialogs = inject(Dialogs);
  private readonly ages = computed(() => this.data.value()?.projection?.points ?? []);

  private readonly retireAge = computed(() =>
    Math.max(this.data.value()?.plan?.retireAge ?? 0, this.ages()[0]?.age ?? 0),
  );

  protected scheduleSaving(amount: number): void {
    this.dialogs.addEntry({
      kind: 'transfer',
      amount: Math.ceil(amount),
      name: 'For retirement',
      toAccountId: this.accounts.all().find((account) => account.forRetirement)?.id ?? '',
      repeats: 'monthly',
    });
  }
}

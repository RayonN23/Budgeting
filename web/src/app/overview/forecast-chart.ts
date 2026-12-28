import { Component, computed, input, signal } from '@angular/core';
import { DueItem, ForecastDay } from '../core/api-types';
import { formatDay, formatLongDay } from '../core/dates';
import { formatChange, formatMoney } from '../core/money';
import { ChoiceGroup } from '../shared/choice-group';
import { DayPipe } from '../shared/day-pipe';
import { ChartMark, ChartPoint, ChartTick, LineChart } from '../shared/line-chart';
import { MoneyPipe } from '../shared/money-pipe';

type View = 'chart' | 'table';

const VIEWS = [
  { value: 'chart', label: 'Chart' },
  { value: 'table', label: 'Table' },
] as const;

const DAYS_BETWEEN_TICKS = 20;

/** Everyday money for the next two months, with the paydays marked. */
@Component({
  selector: 'app-forecast-chart',
  imports: [ChoiceGroup, DayPipe, LineChart, MoneyPipe],
  templateUrl: './forecast-chart.html',
})
export class ForecastChart {
  readonly forecast = input.required<readonly ForecastDay[]>();
  /** What the user calls their pay. Null when none is scheduled. */
  readonly payName = input.required<string | null>();

  protected readonly views = VIEWS;
  protected readonly view = signal<View>('chart');

  protected readonly points = computed(() =>
    this.forecast().map((day, index): ChartPoint => ({
      x: index,
      y: day.balance,
      title: index === 0 ? 'Today' : formatLongDay(day.date),
      value: formatMoney(day.balance),
      notes: day.items.filter(movesMoney).map((item) => `${item.name} ${formatChange(item.effect)}`),
    })),
  );

  protected readonly ticks = computed(() => {
    const paydays = this.ticksWhere((day) => day.items.some((item) => this.isPay(item)));
    return paydays.length > 0 ? paydays : this.ticksWhere((_, index) => index % DAYS_BETWEEN_TICKS === 0);
  });

  /** Null for a line that never moves, which has no low point worth naming. */
  protected readonly lowest = computed(() => {
    const balances = this.forecast().map((day) => day.balance);
    const balance = Math.min(...balances);
    const index = balances.indexOf(balance);
    const day = this.forecast()[index];
    return day && balance < Math.max(...balances) ? { index, balance, date: day.date } : null;
  });

  protected readonly marks = computed((): ChartMark[] => {
    const lowest = this.lowest();
    return lowest ? [{ x: lowest.index, y: lowest.balance, label: '', isBad: lowest.balance < 0 }] : [];
  });

  protected readonly busyDays = computed(() =>
    this.forecast()
      .map((day) => ({ ...day, items: day.items.filter(movesMoney) }))
      .filter((day) => day.items.length > 0),
  );

  private ticksWhere(isTick: (day: ForecastDay, index: number) => boolean): ChartTick[] {
    return this.forecast().flatMap((day, index) =>
      isTick(day, index) ? [{ x: index, label: formatDay(day.date), isStrong: this.payName() !== null }] : [],
    );
  }

  private isPay(item: DueItem): boolean {
    return item.kind === 'income' && item.name === this.payName();
  }
}

function movesMoney(item: DueItem): boolean {
  return item.effect !== 0;
}

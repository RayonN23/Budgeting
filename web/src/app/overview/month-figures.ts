import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Overview, Retirement } from '../core/api-types';
import { formatMoney } from '../core/money';
import { MoneyPipe } from '../shared/money-pipe';

const USUAL_RETIREMENT_AGE = 65;

/** This month beside the same days of last month, then where it all adds up to. */
@Component({
  selector: 'app-month-figures',
  imports: [MoneyPipe, RouterLink],
  template: `
    <div class="section-head"><h2>This month so far</h2></div>
    <dl class="figures">
      @for (figure of thisMonth(); track figure.name) {
        <div class="figures__item">
          <dt>{{ figure.name }}</dt>
          <dd class="figures__value">{{ figure.value | money }}</dd>
          <dd class="figures__note">{{ figure.note }}</dd>
        </div>
      }
    </dl>
    <div class="section-head figures__second"><h2>Long term</h2></div>
    <dl class="figures">
      <div class="figures__item">
        <dt>Net worth</dt>
        <dd class="figures__value">{{ overview().netWorth.total | money }}</dd>
        <dd class="figures__note"><a routerLink="/accounts">See your accounts</a></dd>
      </div>
      <div class="figures__item">
        <dt>At {{ retireAge() }}</dt>
        @if (retirement()?.projection; as projection) {
          <dd class="figures__value">{{ projection.atRetirement | money: 'dollars' }}</dd>
          <dd class="figures__note"><a routerLink="/retirement">See the estimate</a></dd>
        } @else {
          <dd class="figures__value">Not planned yet</dd>
          <dd class="figures__note"><a routerLink="/retirement">Plan your retirement</a></dd>
        }
      </div>
    </dl>
  `,
})
export class MonthFigures {
  readonly overview = input.required<Overview>();
  readonly retirement = input<Retirement>();

  protected readonly retireAge = computed(() => this.retirement()?.plan?.retireAge ?? USUAL_RETIREMENT_AGE);

  protected readonly thisMonth = computed(() => {
    const { thisMonth, lastMonthToDate } = this.overview();
    return [
      { name: 'Income', value: thisMonth.income, note: comparison(thisMonth.income, lastMonthToDate.income) },
      { name: 'Spent', value: thisMonth.spent, note: comparison(thisMonth.spent, lastMonthToDate.spent) },
      { name: 'Saved', value: thisMonth.saved, note: comparison(thisMonth.saved, lastMonthToDate.saved) },
    ];
  });
}

function comparison(now: number, before: number): string {
  if (before === 0) {
    return 'Nothing by this day last month';
  }
  const change = now - before;
  if (change === 0) {
    return 'The same as by this day last month';
  }
  return `${formatMoney(Math.abs(change))} ${change > 0 ? 'more' : 'less'} than by this day last month`;
}

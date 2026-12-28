import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CategorySpending as Spending } from '../core/api-types';
import { Dialogs } from '../core/dialogs';
import { MoneyPipe } from '../shared/money-pipe';

/** Every bar is drawn on the same dollar scale, so a longer bar always means more money. */
@Component({
  selector: 'app-category-spending',
  imports: [MoneyPipe, RouterLink],
  templateUrl: './category-spending.html',
})
export class CategorySpending {
  readonly categories = input.required<readonly Spending[]>();

  protected readonly dialogs = inject(Dialogs);

  protected readonly rows = computed(() => {
    const amounts = this.categories().flatMap(({ spent, limit }) => [spent, limit ?? 0]);
    const longest = Math.max(1, ...amounts);
    const percent = (amount: number) => (Math.max(0, amount) / longest) * 100;
    return this.categories().map((row) => {
      const over = row.limit === null ? 0 : Math.max(0, row.spent - row.limit);
      return {
        ...row,
        over,
        withinLimit: percent(row.spent - over),
        overLimit: percent(over),
        limitAt: row.limit === null ? null : percent(row.limit),
      };
    });
  });
}

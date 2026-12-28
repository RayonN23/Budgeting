import { Component, computed, inject, input } from '@angular/core';
import { ForecastDay, UntilPay } from '../core/api-types';
import { Dialogs } from '../core/dialogs';
import { DayPipe } from '../shared/day-pipe';
import { MoneyPipe } from '../shared/money-pipe';

/**
 * The next pay as a slip in the pocket, and in the pocket what is left before it comes. The lines add up to the
 * figure at the top of the page, so nobody has to take it on trust.
 */
@Component({
  selector: 'app-payday-ledger',
  imports: [DayPipe, MoneyPipe],
  templateUrl: './payday-ledger.html',
})
export class PaydayLedger {
  readonly untilPay = input.required<UntilPay>();
  readonly forecast = input.required<readonly ForecastDay[]>();

  protected readonly dialogs = inject(Dialogs);

  protected readonly items = computed(() =>
    this.forecast()
      .filter((day) => day.date <= this.untilPay().through)
      .flatMap((day) => day.items)
      .filter((item) => item.effect !== 0),
  );
}

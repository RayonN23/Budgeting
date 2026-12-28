import { Component, computed, inject } from '@angular/core';
import { Accounts } from '../core/accounts';
import { Holding } from '../core/api-types';
import { formatDay } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { liveData, together } from '../core/live-data';
import { formatMoney, formatPercent } from '../core/money';
import { AmountPipe } from '../shared/amount-pipe';
import { MoneyPipe } from '../shared/money-pipe';
import { PercentPipe } from '../shared/percent-pipe';
import { Waiting } from '../shared/waiting';
import { byAccount, Growth, growthOf, percentOf, sharesOf } from './portfolio';

@Component({
  selector: 'app-investments-page',
  imports: [AmountPipe, MoneyPipe, PercentPipe, Waiting],
  templateUrl: './investments-page.html',
})
export class InvestmentsPage {
  protected readonly dialogs = inject(Dialogs);
  private readonly allAccounts = inject(Accounts);
  protected readonly data = together(
    liveData<readonly Holding[]>(() => '/api/holdings'),
    this.allAccounts.data,
  );
  protected readonly percentOf = percentOf;

  protected readonly accounts = computed(() => this.allAccounts.ofKind('investment'));
  protected readonly total = computed(() => this.accounts().reduce((sum, account) => sum + account.balance, 0));
  protected readonly groups = computed(() => byAccount(this.accounts(), this.holdings()));
  protected readonly shares = computed(() => sharesOf(this.accounts(), this.holdings()));

  /** Prices are typed in, so this says how old the oldest one is. */
  protected readonly summary = computed(() => {
    const oldest = this.holdings()
      .map((holding) => holding.pricedOn)
      .sort()[0];
    return oldest ? `${worthOf(growthOf(this.holdings()))} Prices are from ${formatDay(oldest)}.` : '';
  });

  private readonly holdings = computed(() => this.data.value() ?? []);

  protected gainOf(holdings: readonly Holding[]): number {
    return growthOf(holdings).gain;
  }
}

function worthOf({ gain, percent }: Growth): string {
  const amount = formatMoney(Math.abs(gain));
  const share = percent === null ? '' : ` (${formatPercent(Math.abs(percent))})`;
  return `Your investments are worth ${amount}${share} ${gain < 0 ? 'less' : 'more'} than you paid.`;
}

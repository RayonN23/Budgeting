import { Component, computed, inject } from '@angular/core';
import { Accounts } from '../core/accounts';
import { Holding } from '../core/api-types';
import { formatDay } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { liveData } from '../core/live-data';
import { AmountPipe } from '../shared/amount-pipe';
import { MoneyPipe } from '../shared/money-pipe';
import { PercentPipe } from '../shared/percent-pipe';
import { Waiting } from '../shared/waiting';
import { byAccount, growthOf, percentOf, sharesOf } from './portfolio';

@Component({
  selector: 'app-investments-page',
  imports: [AmountPipe, MoneyPipe, PercentPipe, Waiting],
  templateUrl: './investments-page.html',
})
export class InvestmentsPage {
  protected readonly dialogs = inject(Dialogs);
  protected readonly data = liveData<readonly Holding[]>(() => '/api/holdings');
  protected readonly percentOf = percentOf;

  protected readonly accounts = computed(() => this.allAccounts.ofKind('investment'));
  protected readonly total = computed(() => this.accounts().reduce((sum, account) => sum + account.balance, 0));
  protected readonly groups = computed(() => byAccount(this.accounts(), this.holdings()));
  protected readonly shares = computed(() => sharesOf(this.accounts(), this.holdings()));
  protected readonly growth = computed(() => (this.holdings().length > 0 ? growthOf(this.holdings()) : null));

  /** Prices are typed in, so the page says how old the oldest one is. */
  protected readonly priceNote = computed(() => {
    const oldest = this.holdings()
      .map((holding) => holding.pricedOn)
      .sort()[0];
    return oldest ? `Prices are from ${formatDay(oldest)}.` : '';
  });

  private readonly allAccounts = inject(Accounts);
  private readonly holdings = computed(() => this.data.value() ?? []);

  protected gainOf(holdings: readonly Holding[]): number {
    return growthOf(holdings).gain;
  }
}

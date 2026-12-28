import { Component, computed, inject } from '@angular/core';
import { Accounts } from '../core/accounts';
import { Account, AccountKind } from '../core/api-types';
import { Dialogs } from '../core/dialogs';
import { ACCOUNT_KINDS, PLANS } from '../core/labels';
import { DayPipe } from '../shared/day-pipe';
import { MoneyPipe } from '../shared/money-pipe';
import { Waiting } from '../shared/waiting';

const ORDER: readonly AccountKind[] = ['chequing', 'savings', 'investment', 'creditCard'];

@Component({
  selector: 'app-accounts-page',
  imports: [DayPipe, MoneyPipe, Waiting],
  templateUrl: './accounts-page.html',
})
export class AccountsPage {
  protected readonly accounts = inject(Accounts);
  protected readonly dialogs = inject(Dialogs);

  /** What a card owes is below zero here, so the column adds up to the total under it. */
  protected readonly rows = computed(() =>
    ORDER.flatMap((kind) => this.accounts.ofKind(kind)).map((account) => ({
      ...account,
      signed: account.kind === 'creditCard' ? -account.balance : account.balance,
    })),
  );

  protected readonly netWorth = computed(() => this.rows().reduce((total, account) => total + account.signed, 0));
  protected readonly owed = computed(() =>
    this.accounts.ofKind('creditCard').reduce((total, card) => total + card.balance, 0),
  );
  protected readonly held = computed(() => this.netWorth() + this.owed());

  protected kindOf(account: Account): string {
    return account.plan === 'none'
      ? ACCOUNT_KINDS[account.kind]
      : `${ACCOUNT_KINDS[account.kind]}, ${PLANS[account.plan]}`;
  }
}

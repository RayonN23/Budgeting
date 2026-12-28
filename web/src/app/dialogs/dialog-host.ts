import { Component, inject } from '@angular/core';
import { Dialogs } from '../core/dialogs';
import { AccountDialog } from './account-dialog';
import { EntryDialog } from './entry-dialog';
import { GoalDialog } from './goal-dialog';
import { HoldingDialog } from './holding-dialog';
import { LimitDialog } from './limit-dialog';
import { PricesDialog } from './prices-dialog';

/** Shows whichever form a page asked for. */
@Component({
  selector: 'app-dialog-host',
  imports: [AccountDialog, EntryDialog, GoalDialog, HoldingDialog, LimitDialog, PricesDialog],
  template: `
    @if (dialogs.current(); as request) {
      @switch (request.name) {
        @case ('entry') {
          <app-entry-dialog [start]="request.start" />
        }
        @case ('transaction') {
          <app-entry-dialog [transaction]="request.transaction" />
        }
        @case ('recurring') {
          <app-entry-dialog [item]="request.item" />
        }
        @case ('account') {
          <app-account-dialog [account]="request.account" [kind]="request.kind ?? 'chequing'" />
        }
        @case ('goal') {
          <app-goal-dialog [goal]="request.goal" />
        }
        @case ('holding') {
          <app-holding-dialog [holding]="request.holding" [accountId]="request.accountId ?? ''" />
        }
        @case ('prices') {
          <app-prices-dialog [holdings]="request.holdings" />
        }
        @case ('limit') {
          <app-limit-dialog [spending]="request.spending" />
        }
      }
    }
  `,
})
export class DialogHost {
  protected readonly dialogs = inject(Dialogs);
}

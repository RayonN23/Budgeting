import { Injectable, signal } from '@angular/core';
import {
  Account,
  AccountKind,
  Cadence,
  CategorySpending,
  EntryKind,
  Goal,
  Holding,
  RecurringItem,
  Transaction,
} from './api-types';

/** What a new entry starts with. Everything here can be changed in the form. */
export interface EntryStart {
  readonly kind?: EntryKind;
  readonly category?: string;
  readonly amount?: number;
  readonly name?: string;
  readonly toAccountId?: string;
  readonly repeats?: Cadence;
}

export type DialogRequest =
  | { readonly name: 'entry'; readonly start: EntryStart }
  | { readonly name: 'transaction'; readonly transaction: Transaction }
  | { readonly name: 'recurring'; readonly item: RecurringItem }
  | { readonly name: 'account'; readonly account?: Account; readonly kind?: AccountKind }
  | { readonly name: 'goal'; readonly goal?: Goal }
  | { readonly name: 'holding'; readonly holding?: Holding; readonly accountId?: string }
  | { readonly name: 'prices'; readonly holdings: readonly Holding[] }
  | { readonly name: 'limit'; readonly spending?: CategorySpending };

/**
 * Opens a form over the current page. There is one at a time. The page frame provides it, so a form that was
 * open when the sign-in ran out isn't there for the next person who signs in.
 */
@Injectable()
export class Dialogs {
  private readonly request = signal<DialogRequest | null>(null);

  readonly current = this.request.asReadonly();

  open(request: DialogRequest): void {
    this.request.set(request);
  }

  addEntry(start: EntryStart = {}): void {
    this.open({ name: 'entry', start });
  }

  addPay(): void {
    this.addEntry({ kind: 'income', category: 'Salary', repeats: 'biweekly' });
  }

  clear(): void {
    this.request.set(null);
  }
}

import { Component, computed, inject, input } from '@angular/core';
import { Params, Router, RouterLink } from '@angular/router';
import { Accounts } from '../core/accounts';
import { Transaction } from '../core/api-types';
import { addMonths, isMonth, monthOf, today } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { ENTRY_KINDS, choicesOf } from '../core/labels';
import { liveData, together } from '../core/live-data';
import { formatMoney } from '../core/money';
import { DayPipe } from '../shared/day-pipe';
import { Icon } from '../shared/icon';
import { MoneyPipe } from '../shared/money-pipe';
import { MonthPipe } from '../shared/month-pipe';
import { Waiting } from '../shared/waiting';
import { matches, totalsOf, TransactionFilter } from './transaction-filter';

/** One month of entries. The month and the filters are in the address, so a view can be kept or shared. */
@Component({
  selector: 'app-transactions-page',
  imports: [DayPipe, Icon, MoneyPipe, MonthPipe, RouterLink, Waiting],
  templateUrl: './transactions-page.html',
})
export class TransactionsPage {
  readonly month = input<string>();
  readonly q = input<string>();
  readonly kind = input<string>();
  readonly category = input<string>();
  readonly account = input<string>();

  protected readonly accounts = inject(Accounts);
  protected readonly dialogs = inject(Dialogs);
  protected readonly kinds = choicesOf(ENTRY_KINDS);

  protected readonly shownMonth = computed(() => {
    const month = this.month();
    return isMonth(month) ? month : monthOf(today());
  });

  protected readonly data = together(
    liveData<readonly Transaction[]>(() => `/api/transactions?month=${this.shownMonth()}`),
    this.accounts.data,
  );

  protected readonly previousMonth = computed(() => addMonths(this.shownMonth(), -1));

  /** Null in the current month, because nothing can be recorded ahead of time. */
  protected readonly nextMonth = computed(() =>
    this.shownMonth() < monthOf(today()) ? addMonths(this.shownMonth(), 1) : null,
  );

  protected readonly filter = computed((): TransactionFilter => ({
    text: this.q() ?? '',
    kind: this.kind() ?? '',
    category: this.category() ?? '',
    account: this.account() ?? '',
  }));

  protected readonly isFiltered = computed(() => Object.values(this.filter()).some((value) => value !== ''));
  protected readonly shown = computed(() => (this.data.value() ?? []).filter((entry) => matches(entry, this.filter())));

  protected readonly summary = computed(() => {
    const all = this.data.value();
    if (!all?.length) {
      return '';
    }
    const { income, spent } = totalsOf(this.shown());
    const count = this.isFiltered() ? `${this.shown().length} of ${all.length}` : `${all.length}`;
    return `${count} ${all.length === 1 ? 'entry' : 'entries'}: ${formatMoney(income)} in and ${formatMoney(spent)} out`;
  });

  /** The categories that are there to choose from this month, and the chosen one even when it isn't. */
  protected readonly categories = computed(() => {
    const used = (this.data.value() ?? []).map((entry) => entry.category);
    const chosen = this.filter().category;
    return [...new Set(chosen ? [...used, chosen] : used)].sort((a, b) => a.localeCompare(b));
  });

  private readonly router = inject(Router);

  /** The day is shown once, on its first entry. */
  protected isSameDay(index: number): boolean {
    return this.shown()[index]?.date === this.shown()[index - 1]?.date;
  }

  protected accountOf(entry: Transaction): string {
    const from = this.accounts.nameOf(entry.accountId);
    const to = this.accounts.nameOf(entry.toAccountId);
    return from && to ? `${from} to ${to}` : from || to;
  }

  protected show(change: Params): void {
    const queryParams = Object.fromEntries(Object.entries(change).map(([name, value]) => [name, value || null]));
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl: true });
  }

  protected clear(): void {
    this.show({ q: null, kind: null, category: null, account: null });
  }
}

import { HttpClient, httpResource } from '@angular/common/http';
import { Component, computed, inject, linkedSignal, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Accounts } from '../core/accounts';
import { ImportPreview, ImportResult, PreviewRow } from '../core/api-types';
import { monthOf } from '../core/dates';
import { Dialogs } from '../core/dialogs';
import { formatMoney } from '../core/money';
import { messageOf, Saving } from '../core/saving';
import { DayPipe } from '../shared/day-pipe';
import { MoneyPipe } from '../shared/money-pipe';
import { Waiting } from '../shared/waiting';
import { ChosenRow, changeRow, chooseAll, toImport, withFirstChoice } from './import-rows';
import { decodeStatement } from './statement-text';

const TRANSFER = 'Transfer';

const STATUS_TEXTS: Readonly<Record<PreviewRow['status'], string>> = {
  new: '',
  imported: 'Imported before',
  maybeRecorded: 'Looks like an entry you already have',
};

/** Nothing is saved until the user has seen the rows and pressed the button at the end. */
@Component({
  selector: 'app-import-page',
  imports: [DayPipe, MoneyPipe, RouterLink, Waiting],
  templateUrl: './import-page.html',
})
export class ImportPage {
  protected readonly accounts = inject(Accounts);
  protected readonly dialogs = inject(Dialogs);

  protected readonly accountId = signal('');
  protected readonly flipSign = signal(false);
  protected readonly sourceAccount = signal<string | null>(null);
  protected readonly isSaving = signal(false);
  protected readonly result = signal<ImportResult | null>(null);

  protected readonly preview = httpResource<ImportPreview>(() => {
    const accountId = this.accountId();
    const csv = this.csv();
    return accountId && csv
      ? {
          url: '/api/import/preview',
          method: 'POST',
          body: { accountId, csv, sourceAccount: this.sourceAccount(), flipSign: this.flipSign() },
        }
      : undefined;
  });

  protected readonly rows = linkedSignal<ChosenRow[]>(() =>
    this.preview.hasValue() ? withFirstChoice(this.preview.value().rows) : [],
  );

  protected readonly sourceAccounts = computed(() =>
    this.preview.hasValue() ? this.preview.value().sourceAccounts : [],
  );

  protected readonly problem = computed(() => {
    const error = this.preview.error();
    return this.saveProblem() || (error ? messageOf(error) : '');
  });

  protected readonly chosen = computed(() => this.rows().filter((row) => row.isChosen));
  protected readonly choosable = computed(() => this.rows().filter((row) => row.status !== 'imported').length);
  protected readonly accountName = computed(() => this.accounts.nameOf(this.accountId()));

  protected readonly summary = computed(() => {
    const count = this.rows().length;
    return `${count} ${count === 1 ? 'row' : 'rows'} in the file`;
  });

  protected readonly chosenSummary = computed(() => {
    const amounts = this.chosen().map((row) => row.amount);
    const moneyIn = amounts.filter((amount) => amount > 0).reduce((total, amount) => total + amount, 0);
    const moneyOut = amounts.filter((amount) => amount < 0).reduce((total, amount) => total - amount, 0);
    return `${formatMoney(moneyIn)} in and ${formatMoney(moneyOut)} out`;
  });

  /** The month to show after the import, which is the latest one in the file. */
  protected readonly lastMonth = computed(() => {
    const dates = this.rows().map((row) => row.date);
    const last = dates.sort().at(-1);
    return last ? monthOf(last) : null;
  });

  private readonly http = inject(HttpClient);
  private readonly saving = inject(Saving);
  private readonly csv = signal('');
  private readonly saveProblem = signal('');

  protected async read(file: File | undefined): Promise<void> {
    this.saveProblem.set('');
    this.sourceAccount.set(null);
    this.csv.set(file ? decodeStatement(await file.arrayBuffer()) : '');
  }

  protected change(key: string, change: Partial<ChosenRow>): void {
    this.rows.update((rows) => changeRow(rows, key, change));
  }

  protected chooseAll(isChosen: boolean): void {
    this.rows.update((rows) => chooseAll(rows, isChosen));
  }

  protected statusOf(row: ChosenRow): string {
    return STATUS_TEXTS[row.status];
  }

  /** Moving money between accounts isn't income or spending, whichever way it went. */
  protected categoriesFor(row: ChosenRow): readonly string[] {
    const lists = this.accounts.categories.value();
    return [...((row.amount > 0 ? lists?.income : lists?.expense) ?? []), TRANSFER];
  }

  protected async save(): Promise<void> {
    this.isSaving.set(true);
    this.saveProblem.set('');
    try {
      const body = { accountId: this.accountId(), rows: toImport(this.rows()) };
      this.result.set(await this.saving.send(this.http.post<ImportResult>('/api/import', body)));
    } catch (error) {
      this.saveProblem.set(messageOf(error));
    } finally {
      this.isSaving.set(false);
    }
  }

  protected startOver(): void {
    this.result.set(null);
    this.csv.set('');
    this.flipSign.set(false);
    this.sourceAccount.set(null);
  }
}

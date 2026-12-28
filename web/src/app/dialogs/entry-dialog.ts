import { Component, computed, effect, inject, input, OnInit, signal, untracked } from '@angular/core';
import { form, FormRoot, maxLength, required, submit, validate } from '@angular/forms/signals';
import { Accounts } from '../core/accounts';
import { EntryKind, RecurringInput, RecurringItem, Transaction, TransactionInput } from '../core/api-types';
import { today } from '../core/dates';
import { EntryStart } from '../core/dialogs';
import { CADENCES, choicesOf, ENTRY_KINDS } from '../core/labels';
import { formatMoney } from '../core/money';
import { whenComplete } from '../core/submission';
import { TEXT_LIMITS } from '../core/text-limits';
import { ChoiceGroup } from '../shared/choice-group';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { EntryModel, modelOfRecurring, modelOfTransaction, toRecurring, toTransaction } from './entry-model';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

const DAYS_IN_LONGEST_MONTH = 31;

const LABELS: Readonly<Record<EntryKind, { readonly name: string; readonly account: string }>> = {
  expense: { name: 'What for', account: 'Paid from' },
  income: { name: 'From whom', account: 'Paid into' },
  transfer: { name: 'What for', account: 'From' },
};

/**
 * One form for a single entry and for one that repeats, because people think of both as "an expense" and
 * only then of how often it comes.
 */
@Component({
  selector: 'app-entry-dialog',
  imports: [ChoiceGroup, FIELD, FormActions, FormRoot, Modal, NumberInput],
  templateUrl: './entry-dialog.html',
})
export class EntryDialog extends FormDialog implements OnInit {
  readonly start = input<EntryStart>({});
  readonly transaction = input<Transaction>();
  readonly item = input<RecurringItem>();

  protected readonly accounts = inject(Accounts);

  protected readonly kinds = choicesOf(ENTRY_KINDS);
  protected readonly days = Array.from({ length: DAYS_IN_LONGEST_MONTH }, (_, index) => String(index + 1));
  protected readonly added = signal('');

  protected readonly model = signal<EntryModel>({
    kind: 'expense',
    amount: null,
    name: '',
    category: '',
    accountId: '',
    toAccountId: '',
    date: today(),
    repeats: 'never',
    secondDay: '',
    endDate: '',
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.amount, { message: 'Enter an amount' });
      required(path.name, {
        message: 'Say what it is',
        when: ({ valueOf }) => valueOf(path.kind) !== 'transfer',
      });
      maxLength(path.name, ({ valueOf }) =>
        valueOf(path.repeats) === 'never' ? TEXT_LIMITS.description : TEXT_LIMITS.name,
      );
      required(path.date, { message: 'Choose a date' });
      required(path.category, {
        message: 'Choose a category',
        when: ({ valueOf }) => valueOf(path.kind) !== 'transfer',
      });
      required(path.secondDay, {
        message: 'Choose a day',
        when: ({ valueOf }) => valueOf(path.repeats) === 'twiceAMonth',
      });
      validate(path.date, ({ value, valueOf }) =>
        valueOf(path.repeats) === 'never' && value() > today()
          ? { kind: 'future', message: 'Use today or earlier, or choose how it repeats' }
          : undefined,
      );
    },
    { submission: whenComplete((entry) => this.save(entry, this.put(this.list(), this.id(), this.body()))) },
  );

  protected readonly isNew = computed(() => !this.transaction() && !this.item());
  protected readonly isTransfer = computed(() => this.model().kind === 'transfer');
  protected readonly repeats = computed(() => this.model().repeats !== 'never');
  protected readonly labels = computed(() => LABELS[this.model().kind]);

  protected readonly categories = computed(() => {
    const lists = this.accounts.categories.value();
    return (this.model().kind === 'income' ? lists?.income : lists?.expense) ?? [];
  });

  // An item that already repeats can stop on a last date, but it can't turn into a single entry.
  protected readonly cadences = computed(() => [
    ...(this.item() ? [] : [{ value: 'never', label: 'Does not repeat' }]),
    ...choicesOf(CADENCES),
  ]);

  protected readonly heading = computed(() => {
    const name = this.transaction()?.description ?? this.item()?.name;
    return name ? `Change ${name}` : 'Add an entry';
  });

  protected readonly deleteQuestion = computed(() => {
    if (this.isNew()) {
      return '';
    }
    return this.item() ? 'Delete this and stop recording it? Past entries stay in Transactions.' : 'Delete this entry?';
  });

  protected readonly id = computed(() => this.transaction()?.id ?? this.item()?.id);
  protected readonly list = computed(() => (this.repeats() ? '/api/recurring' : '/api/transactions'));

  constructor() {
    super();
    // The accounts can arrive after the form has opened.
    effect(() => {
      const account = this.accounts.everyday();
      untracked(() => {
        if (account && this.isNew() && !this.model().accountId) {
          this.model.update((model) => ({ ...model, accountId: account.id }));
        }
      });
    });
    // Groceries is no category for pay, so a choice made for the other kind is dropped.
    effect(() => {
      const categories = this.categories();
      untracked(() => {
        const chosen = this.model().category;
        if (chosen && categories.length > 0 && !this.isTransfer() && !categories.includes(chosen)) {
          this.model.update((model) => ({ ...model, category: '' }));
        }
      });
    });
  }

  ngOnInit(): void {
    const transaction = this.transaction();
    const item = this.item();
    if (transaction) {
      this.model.set(modelOfTransaction(transaction));
    } else if (item) {
      this.model.set(modelOfRecurring(item, today()));
    } else {
      this.model.update((model) => ({ ...model, ...this.start() }));
    }
  }

  protected async saveAndAddAnother(): Promise<void> {
    const { name, amount } = this.named();
    const send = whenComplete<EntryModel>((entry) =>
      this.saving.submit(entry, this.put(this.list(), undefined, this.body())),
    );
    if (await submit(this.form, send)) {
      this.added.set(`${name}, ${formatMoney(amount ?? 0)}, is saved`);
      this.form().reset({ ...this.model(), amount: null, name: '', category: '' });
      this.form.amount().focusBoundControl();
    }
  }

  // A transfer says enough by where it goes, so its name can be left out.
  private named(): EntryModel {
    const model = this.model();
    const target = this.accounts.nameOf(model.toAccountId);
    return model.name.trim() ? model : { ...model, name: target ? `To ${target}` : 'Transfer' };
  }

  private body(): TransactionInput | RecurringInput {
    const model = this.named();
    return model.repeats === 'never' ? toTransaction(model) : toRecurring(model, model.repeats);
  }
}

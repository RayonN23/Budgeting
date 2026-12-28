import { Component, computed, input, OnInit, signal } from '@angular/core';
import { form, FormRoot, required } from '@angular/forms/signals';
import { Account, AccountInput, AccountKind, RegisteredPlan } from '../core/api-types';
import { ACCOUNT_KINDS, choicesOf, PLANS } from '../core/labels';
import { whenComplete } from '../core/submission';
import { limitLength, TEXT_LIMITS } from '../core/text-limits';
import { ChoiceGroup } from '../shared/choice-group';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

interface AccountModel {
  name: string;
  institution: string;
  kind: AccountKind;
  plan: RegisteredPlan;
  balance: number | null;
  forRetirement: boolean;
}

const BALANCE_TEXTS: Readonly<Record<AccountKind, { readonly label: string; readonly hint: string }>> = {
  chequing: { label: 'Balance today', hint: 'Entries you add from now on change it' },
  savings: { label: 'Balance today', hint: 'Entries you add from now on change it' },
  creditCard: { label: 'Amount owed today', hint: 'Purchases you add from now on raise it' },
  investment: { label: 'Cash in the account', hint: 'Shares and funds are added under Investments' },
};

@Component({
  selector: 'app-account-dialog',
  imports: [ChoiceGroup, FIELD, FormActions, FormRoot, Modal, NumberInput],
  templateUrl: './account-dialog.html',
})
export class AccountDialog extends FormDialog implements OnInit {
  readonly account = input<Account>();
  /** The kind a new account starts with. */
  readonly kind = input<AccountKind>('chequing');

  protected readonly kinds = choicesOf(ACCOUNT_KINDS);
  protected readonly plans = choicesOf(PLANS);
  protected readonly banks = ['RBC', 'American Express', 'Wealthsimple'];

  protected readonly model = signal<AccountModel>({
    name: '',
    institution: '',
    kind: 'chequing',
    plan: 'none',
    balance: null,
    forRetirement: false,
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.name, { message: 'Give the account a name' });
      limitLength(path.name, TEXT_LIMITS.name);
      limitLength(path.institution, TEXT_LIMITS.name);
      required(path.balance, { message: 'Enter an amount. Zero is fine' });
    },
    {
      submission: whenComplete((account) =>
        this.save(account, this.put('/api/accounts', this.account()?.id, this.body())),
      ),
    },
  );

  protected readonly heading = computed(() => {
    const account = this.account();
    return account ? `Change ${account.name}` : 'Add an account';
  });

  protected readonly balanceText = computed(() => BALANCE_TEXTS[this.model().kind]);
  protected readonly holdsSavings = computed(() => ['savings', 'investment'].includes(this.model().kind));

  ngOnInit(): void {
    const account = this.account();
    if (account) {
      const { name, institution, kind, plan, cash, forRetirement } = account;
      this.model.set({ name, institution, kind, plan, balance: cash, forRetirement });
    } else {
      this.model.update((model) => ({ ...model, kind: this.kind() }));
    }
  }

  private body(): AccountInput {
    const model = this.model();
    return { ...model, balance: model.balance ?? 0 };
  }
}

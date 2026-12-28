import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { form, FormRoot, required } from '@angular/forms/signals';
import { Accounts } from '../core/accounts';
import { Holding, HoldingInput } from '../core/api-types';
import { whenComplete } from '../core/submission';
import { limitLength, TEXT_LIMITS } from '../core/text-limits';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

interface HoldingModel {
  accountId: string;
  symbol: string;
  name: string;
  quantity: number | null;
  bookCost: number | null;
  price: number | null;
}

@Component({
  selector: 'app-holding-dialog',
  imports: [FIELD, FormActions, FormRoot, Modal, NumberInput],
  templateUrl: './holding-dialog.html',
})
export class HoldingDialog extends FormDialog implements OnInit {
  readonly holding = input<Holding>();
  readonly accountId = input('');

  protected readonly accounts = inject(Accounts);
  protected readonly investments = computed(() => this.accounts.ofKind('investment'));

  protected readonly model = signal<HoldingModel>({
    accountId: '',
    symbol: '',
    name: '',
    quantity: null,
    bookCost: null,
    price: null,
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.symbol, { message: 'Enter the symbol' });
      limitLength(path.symbol, TEXT_LIMITS.symbol);
      limitLength(path.name, TEXT_LIMITS.name);
      required(path.accountId, { message: 'Choose an account' });
      required(path.quantity, { message: 'Enter how many you own' });
      required(path.price, { message: 'Enter the price of one' });
      required(path.bookCost, { message: 'Enter what you paid. Zero is fine' });
    },
    {
      submission: whenComplete((holding) =>
        this.save(holding, this.put('/api/holdings', this.holding()?.id, this.body())),
      ),
    },
  );

  protected readonly heading = computed(() => {
    const holding = this.holding();
    return holding ? `Change ${holding.symbol}` : 'Add an investment';
  });

  ngOnInit(): void {
    const holding = this.holding();
    if (holding) {
      const { accountId, symbol, name, quantity, bookCost, price } = holding;
      this.model.set({ accountId, symbol, name, quantity, bookCost, price });
    } else {
      const accountId = this.accountId() || (this.investments()[0]?.id ?? '');
      this.model.update((model) => ({ ...model, accountId }));
    }
  }

  private body(): HoldingInput {
    const model = this.model();
    return {
      ...model,
      quantity: model.quantity ?? 0,
      bookCost: model.bookCost ?? 0,
      price: model.price ?? 0,
    };
  }
}

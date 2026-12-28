import { Component, input, OnInit, signal } from '@angular/core';
import { applyEach, form, FormRoot, required } from '@angular/forms/signals';
import { forkJoin, Observable, of } from 'rxjs';
import { Holding, HoldingInput } from '../core/api-types';
import { whenComplete } from '../core/submission';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

interface PricesModel {
  prices: { symbol: string; price: number | null }[];
}

/** Every price in one place, because this is the part of tracking investments by hand that comes back most. */
@Component({
  selector: 'app-prices-dialog',
  imports: [FIELD, FormActions, FormRoot, Modal, NumberInput],
  template: `
    <app-modal #modal heading="Update prices" [holdsWork]="form().dirty()" (closed)="dialogs.clear()">
      <form [formRoot]="form">
        <p>The price of one share or unit, in Canadian dollars.</p>
        <div class="form-grid">
          @for (row of form.prices; track $index) {
            <app-field [label]="row.symbol().value()" [field]="row.price">
              <app-number-input [formField]="row.price" [autofocus]="$first" />
            </app-field>
          }
        </div>
        <app-form-actions [form]="form" saveLabel="Save prices" (cancelled)="modal.close()" />
      </form>
    </app-modal>
  `,
})
export class PricesDialog extends FormDialog implements OnInit {
  readonly holdings = input.required<readonly Holding[]>();

  protected readonly model = signal<PricesModel>({ prices: [] });
  protected readonly form = form(
    this.model,
    (path) => applyEach(path.prices, (row) => required(row.price, { message: 'Enter a price' })),
    { submission: whenComplete((prices) => this.save(prices, this.changes())) },
  );

  // The same fund in two accounts has one price.
  ngOnInit(): void {
    const prices = new Map(this.holdings().map((holding) => [holding.symbol, holding.price]));
    this.model.set({ prices: [...prices].map(([symbol, price]) => ({ symbol, price })) });
  }

  // Only what changed is sent, because the server notes the day a price was last set.
  private changes(): Observable<unknown> {
    const prices = new Map(this.model().prices.map(({ symbol, price }) => [symbol, price ?? 0]));
    const requests = this.holdings()
      .map((holding) => ({ holding, price: prices.get(holding.symbol) ?? holding.price }))
      .filter(({ holding, price }) => holding.price !== price)
      .map(({ holding, price }) => this.http.put(`/api/holdings/${holding.id}`, inputOf(holding, price)));
    return requests.length > 0 ? forkJoin(requests) : of(null);
  }
}

function inputOf({ accountId, symbol, name, quantity, bookCost }: Holding, price: number): HoldingInput {
  return { accountId, symbol, name, quantity, bookCost, price };
}

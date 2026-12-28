import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { form, FormRoot, required } from '@angular/forms/signals';
import { Accounts } from '../core/accounts';
import { CategorySpending } from '../core/api-types';
import { whenComplete } from '../core/submission';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

/** The most to spend in one category in a month. Without a category, the form asks for one. */
@Component({
  selector: 'app-limit-dialog',
  imports: [FIELD, FormActions, FormRoot, Modal, NumberInput],
  template: `
    <app-modal #modal [heading]="heading()" [holdsWork]="form().dirty()" (closed)="dialogs.clear()">
      <form [formRoot]="form">
        <div class="form-grid">
          @if (!spending()) {
            <app-field label="Category" [field]="form.category">
              <select [formField]="form.category">
                <option value="" disabled>Choose a category</option>
                @for (category of categories(); track category) {
                  <option [value]="category">{{ category }}</option>
                }
              </select>
            </app-field>
          }
          <app-field label="Most to spend in a month" [field]="form.monthlyLimit">
            <app-number-input [formField]="form.monthlyLimit" />
          </app-field>
        </div>
        <app-form-actions
          [form]="form"
          saveLabel="Save limit"
          [deleteQuestion]="hasLimit() ? 'Remove this limit?' : ''"
          [problem]="problem()"
          (cancelled)="modal.close()"
          (deleted)="remove(address())"
        />
      </form>
    </app-modal>
  `,
})
export class LimitDialog extends FormDialog implements OnInit {
  readonly spending = input<CategorySpending>();

  protected readonly model = signal<{ category: string; monthlyLimit: number | null }>({
    category: '',
    monthlyLimit: null,
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.category, { message: 'Choose a category' });
      required(path.monthlyLimit, { message: 'Enter an amount' });
    },
    // A limit has no id. Its category names it, so setting it for the first time is a change as well.
    {
      submission: whenComplete((limit) =>
        this.save(limit, this.http.put(this.address(), { monthlyLimit: this.model().monthlyLimit })),
      ),
    },
  );

  protected readonly heading = computed(() => {
    const spending = this.spending();
    return spending ? `Limit for ${spending.category}` : 'Set a limit';
  });

  protected readonly categories = computed(() => this.accounts.categories.value()?.expense ?? []);
  protected readonly hasLimit = computed(() => (this.spending()?.limit ?? null) !== null);

  private readonly accounts = inject(Accounts);

  ngOnInit(): void {
    const spending = this.spending();
    if (spending) {
      this.model.set({ category: spending.category, monthlyLimit: spending.limit });
    }
  }

  protected address(): string {
    return `/api/limits/${encodeURIComponent(this.model().category)}`;
  }
}

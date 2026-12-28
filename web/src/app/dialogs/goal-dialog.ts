import { Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { form, FormRoot, required } from '@angular/forms/signals';
import { Accounts } from '../core/accounts';
import { Goal, GoalInput } from '../core/api-types';
import { whenComplete } from '../core/submission';
import { limitLength, TEXT_LIMITS } from '../core/text-limits';
import { FIELD } from '../shared/field';
import { Modal } from '../shared/modal';
import { NumberInput } from '../shared/number-input';
import { FormActions } from './form-actions';
import { FormDialog } from './form-dialog';

interface GoalModel {
  name: string;
  targetAmount: number | null;
  targetDate: string;
  accountId: string;
  savedAmount: number | null;
}

@Component({
  selector: 'app-goal-dialog',
  imports: [FIELD, FormActions, FormRoot, Modal, NumberInput],
  templateUrl: './goal-dialog.html',
})
export class GoalDialog extends FormDialog implements OnInit {
  readonly goal = input<Goal>();

  protected readonly model = signal<GoalModel>({
    name: '',
    targetAmount: null,
    targetDate: '',
    accountId: '',
    savedAmount: 0,
  });

  protected readonly form = form(
    this.model,
    (path) => {
      required(path.name, { message: 'Say what you are saving for' });
      limitLength(path.name, TEXT_LIMITS.name);
      required(path.targetAmount, { message: 'Enter the amount you need' });
    },
    { submission: whenComplete((goal) => this.save(goal, this.put('/api/goals', this.goal()?.id, this.body()))) },
  );

  protected readonly heading = computed(() => {
    const goal = this.goal();
    return goal ? `Change ${goal.name}` : 'Add a goal';
  });

  protected readonly savings = computed(() => this.accounts.ofKind('savings', 'investment', 'chequing'));
  protected readonly accountHint = computed(() =>
    this.model().accountId ? 'Everything in this account counts toward the goal' : '',
  );

  private readonly accounts = inject(Accounts);

  ngOnInit(): void {
    const goal = this.goal();
    if (goal) {
      this.model.set({
        name: goal.name,
        targetAmount: goal.targetAmount,
        targetDate: goal.targetDate ?? '',
        accountId: goal.accountId ?? '',
        savedAmount: goal.accountId ? 0 : goal.saved,
      });
    }
  }

  private body(): GoalInput {
    const model = this.model();
    return {
      name: model.name,
      targetAmount: model.targetAmount ?? 0,
      targetDate: model.targetDate || null,
      accountId: model.accountId || null,
      savedAmount: model.savedAmount ?? 0,
    };
  }
}

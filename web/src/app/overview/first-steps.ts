import { Component, computed, inject, input } from '@angular/core';
import { Overview } from '../core/api-types';
import { Dialogs } from '../core/dialogs';
import { Icon } from '../shared/icon';

/** What the app needs before its figures mean anything. Each step disappears from the list once it is done. */
@Component({
  selector: 'app-first-steps',
  imports: [Icon],
  template: `
    <ol class="steps">
      @for (step of steps(); track step.name) {
        <li class="steps__item" [class.is-done]="step.isDone">
          <span class="steps__number">
            @if (step.isDone) {
              <app-icon name="check" /><span class="visually-hidden">Done</span>
            } @else {
              {{ $index + 1 }}
            }
          </span>
          <div class="steps__text">
            <h2>{{ step.name }}</h2>
            @if (!step.isDone) {
              <p>{{ step.why }}</p>
            }
          </div>
          @if (!step.isDone) {
            <button type="button" class="button" [disabled]="step.isBlocked" (click)="step.start()">
              {{ step.action }}
            </button>
          }
        </li>
      }
    </ol>
  `,
})
export class FirstSteps {
  readonly overview = input.required<Overview>();

  protected readonly steps = computed(() => {
    const { hasAccount, hasPay, hasBill } = this.overview();
    return [
      {
        name: 'Add your accounts',
        why: 'Start with the one your pay goes into. Cards, savings, and investments can follow.',
        action: 'Add an account',
        isDone: hasAccount,
        isBlocked: false,
        start: () => this.dialogs.open({ name: 'account' }),
      },
      {
        name: 'Add your pay',
        why: 'Say how much and how often, and each payday is recorded for you.',
        action: 'Add your pay',
        isDone: hasPay,
        isBlocked: !hasAccount,
        start: () => this.dialogs.addPay(),
      },
      {
        name: 'Add your bills',
        why: 'Rent, phone, and anything else that comes back. They are taken off before you see what is left.',
        action: 'Add a bill',
        isDone: hasBill,
        isBlocked: !hasAccount,
        start: () => this.dialogs.addEntry({ kind: 'expense', repeats: 'monthly' }),
      },
    ];
  });

  private readonly dialogs = inject(Dialogs);
}

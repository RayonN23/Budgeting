import { Component, computed, input, output, signal } from '@angular/core';
import { Field } from '@angular/forms/signals';

/** The buttons at the end of a form, with whatever went wrong that no single field explains. */
@Component({
  selector: 'app-form-actions',
  template: `
    @if (message(); as message) {
      <p class="actions__error" role="alert">{{ message }}</p>
    }
    @if (isAsking()) {
      <div class="actions actions--ask">
        <p>{{ deleteQuestion() }}</p>
        <button type="button" class="button" (click)="isAsking.set(false)">Keep it</button>
        <button type="button" class="button button--danger" (click)="deleted.emit()">Delete</button>
      </div>
    } @else {
      <div class="actions">
        @if (deleteQuestion()) {
          <button type="button" class="button button--quiet actions__delete" (click)="isAsking.set(true)">
            Delete
          </button>
        }
        <button type="button" class="button" (click)="cancelled.emit()">Cancel</button>
        <ng-content />
        <button type="submit" class="button button--primary" [disabled]="form()().submitting()">
          {{ saveLabel() }}
        </button>
      </div>
    }
  `,
})
export class FormActions {
  readonly form = input.required<Field<unknown>>();
  readonly saveLabel = input.required<string>();
  /** Asked before anything is deleted. Empty when there is nothing to delete yet. */
  readonly deleteQuestion = input('');
  readonly problem = input('');
  readonly cancelled = output<void>();
  readonly deleted = output<void>();

  protected readonly isAsking = signal(false);
  protected readonly message = computed(() => this.problem() || this.form()().errors()[0]?.message);
}

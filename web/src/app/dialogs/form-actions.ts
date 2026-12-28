import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { Field } from '@angular/forms/signals';

let nextId = 0;

/** The buttons at the end of a form, with whatever went wrong that no single field explains. */
@Component({
  selector: 'app-form-actions',
  template: `
    @if (message(); as message) {
      <p class="actions__error" role="alert">{{ message }}</p>
    }
    @if (isAsking()) {
      <div class="actions actions--ask" role="group" [attr.aria-labelledby]="questionId">
        <p [id]="questionId">{{ deleteQuestion() }}</p>
        <button #keep type="button" class="button" (click)="ask(false)">Keep it</button>
        <button type="button" class="button button--danger" (click)="deleted.emit()">Delete</button>
      </div>
    } @else {
      <div class="actions">
        @if (deleteQuestion()) {
          <button #delete type="button" class="button button--quiet actions__delete" (click)="ask(true)">Delete</button>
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

  protected readonly questionId = `delete-question-${nextId++}`;
  protected readonly isAsking = signal(false);
  protected readonly message = computed(() => this.problem() || this.form()().errors()[0]?.message);

  private readonly injector = inject(Injector);
  private readonly keepButton = viewChild<ElementRef<HTMLButtonElement>>('keep');
  private readonly deleteButton = viewChild<ElementRef<HTMLButtonElement>>('delete');

  // The button that was pressed goes away, and would take the focus with it.
  protected ask(isAsking: boolean): void {
    this.isAsking.set(isAsking);
    afterNextRender(() => (isAsking ? this.keepButton() : this.deleteButton())?.nativeElement.focus(), {
      injector: this.injector,
    });
  }
}

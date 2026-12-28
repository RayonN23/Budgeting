import { afterNextRender, Component, ElementRef, input, output, viewChild } from '@angular/core';
import { Icon } from './icon';

let nextId = 0;

/** A native dialog, which traps focus, closes on Escape and gives focus back to what opened it. */
@Component({
  selector: 'app-modal',
  imports: [Icon],
  template: `
    <dialog
      #dialog
      class="modal"
      [attr.aria-labelledby]="headingId"
      (close)="closed.emit()"
      (mousedown)="closeFromOutside($event)"
    >
      <div class="modal__body">
        <header class="modal__head">
          <h2 [id]="headingId">{{ heading() }}</h2>
          <button type="button" class="icon-button" aria-label="Close" (click)="close()">
            <app-icon name="x" />
          </button>
        </header>
        <ng-content />
      </div>
    </dialog>
  `,
})
export class Modal {
  readonly heading = input.required<string>();
  /** True once there is something typed in that a stray click must not throw away. */
  readonly holdsWork = input(false);
  readonly closed = output<void>();

  protected readonly headingId = `modal-${nextId++}`;

  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  constructor() {
    afterNextRender(() => this.dialog().nativeElement.showModal());
  }

  close(): void {
    this.dialog().nativeElement.close();
  }

  // The body covers the whole dialog, so a press on the dialog itself landed on the backdrop.
  protected closeFromOutside(event: MouseEvent): void {
    if (event.target === this.dialog().nativeElement && !this.holdsWork()) {
      this.close();
    }
  }
}

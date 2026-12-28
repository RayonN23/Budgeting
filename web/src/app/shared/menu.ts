import { Component, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { Icon, IconName } from './icon';

/** A button that opens a small panel below it. Escape, or a press anywhere else, closes it again. */
@Component({
  selector: 'app-menu',
  imports: [Icon],
  template: `
    <button
      #button
      type="button"
      class="icon-button"
      [attr.aria-label]="label()"
      [attr.aria-expanded]="isOpen()"
      (click)="isOpen.set(!isOpen())"
    >
      <app-icon [name]="icon()" />
    </button>
    @if (isOpen()) {
      <div class="menu__panel"><ng-content /></div>
    }
  `,
  host: {
    class: 'menu',
    '(document:click)': 'closeFromOutside($event)',
    '(keydown.escape)': 'close()',
  },
})
export class Menu {
  readonly label = input.required<string>();
  readonly icon = input.required<IconName>();

  protected readonly isOpen = signal(false);

  private readonly button = viewChild.required<ElementRef<HTMLButtonElement>>('button');
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;

  protected close(): void {
    if (this.isOpen()) {
      this.isOpen.set(false);
      this.button().nativeElement.focus();
    }
  }

  protected closeFromOutside(event: MouseEvent): void {
    if (!this.element.contains(event.target as Node)) {
      this.isOpen.set(false);
    }
  }
}

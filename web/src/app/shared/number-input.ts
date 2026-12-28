import { Component, ElementRef, inject, input, model, output, viewChild } from '@angular/core';
import { FormValueControl, transformedValue } from '@angular/forms/signals';
import { formatAmount, formatNumber, parseNumber } from '../core/money';
import { Field } from './field';

export type NumberKind = 'money' | 'percent' | 'count' | 'year';

const FORMATS: Readonly<Record<NumberKind, (value: number) => string>> = {
  money: formatAmount,
  percent: formatNumber,
  count: formatNumber,
  // 1,991 is not a year.
  year: String,
};

const NOT_A_NUMBER = { kind: 'parse', message: 'Enter a number, such as 1,234.50' };

/**
 * A number the user types or pastes, with or without $ and commas. A native number input would refuse the
 * commas, and would change the value when the page is scrolled over it.
 */
@Component({
  selector: 'app-number-input',
  template: `
    @if (kind() === 'money') {
      <span class="number__unit" aria-hidden="true">$</span>
    }
    <input
      #input
      type="text"
      inputmode="decimal"
      autocomplete="off"
      [id]="field.controlId"
      [attr.aria-describedby]="field.describedBy()"
      [attr.aria-invalid]="field.error() ? 'true' : null"
      [attr.autofocus]="autofocus() ? '' : null"
      [value]="text()"
      (input)="text.set($any($event.target).value)"
      (blur)="finish()"
    />
    @if (kind() === 'percent') {
      <span class="number__unit" aria-hidden="true">%</span>
    }
  `,
  host: { class: 'number' },
})
export class NumberInput implements FormValueControl<number | null> {
  readonly value = model.required<number | null>();
  readonly touch = output<void>();
  readonly kind = input<NumberKind>('money');
  readonly autofocus = input(false);

  protected readonly field = inject(Field);

  private readonly input = viewChild.required<ElementRef<HTMLInputElement>>('input');

  protected readonly text = transformedValue(this.value, {
    parse: (text: string) => {
      const number = parseNumber(text);
      return number === undefined ? { error: NOT_A_NUMBER } : { value: number };
    },
    format: (value) => this.write(value),
  });

  focus(options?: FocusOptions): void {
    this.input().nativeElement.focus(options);
  }

  /** Tidies what was typed, so 1234.5 becomes 1,234.50. */
  protected finish(): void {
    if (this.text.parseErrors().length === 0) {
      this.text.set(this.write(this.value()));
    }
    this.touch.emit();
  }

  private write(value: number | null): string {
    return value === null ? '' : FORMATS[this.kind()](value);
  }
}

import { Component, computed, Directive, inject, input } from '@angular/core';
import { Field as FormFieldRef, FormField } from '@angular/forms/signals';
import { Icon } from './icon';

let nextId = 0;

/** A label above a control, with one line below it for a hint or for what is wrong. */
@Component({
  selector: 'app-field',
  imports: [Icon],
  template: `
    <label class="field__label" [for]="controlId">
      {{ label() }}
      @if (optional()) {
        <span class="field__optional">Optional</span>
      }
    </label>
    <ng-content />
    @if (error(); as message) {
      <p class="field__error" [id]="noteId"><app-icon name="alert" />{{ message }}</p>
    } @else if (hint()) {
      <p class="field__hint" [id]="noteId">{{ hint() }}</p>
    }
  `,
  host: { class: 'field' },
})
export class Field {
  readonly label = input.required<string>();
  readonly field = input.required<FormFieldRef<unknown>>();
  readonly hint = input('');
  readonly optional = input(false);

  readonly controlId = `field-${nextId++}`;
  readonly noteId = `${this.controlId}-note`;

  /** A field the user hasn't left yet is unfinished, not wrong. */
  readonly error = computed(() => {
    const state = this.field()();
    return state.touched() ? state.errors()[0]?.message : undefined;
  });

  readonly describedBy = computed(() => (this.error() || this.hint() ? this.noteId : null));
}

/** Ties a control to the label and the note of the field around it. A checkbox has its own label instead. */
@Directive({
  selector: 'input[formField]:not([type=checkbox]), select[formField], textarea[formField]',
  host: {
    '[id]': 'field.controlId',
    '[attr.aria-describedby]': 'field.describedBy()',
    '[attr.aria-invalid]': 'field.error() ? "true" : null',
  },
})
export class FieldControl {
  protected readonly field = inject(Field);
}

export const FIELD = [Field, FieldControl, FormField] as const;

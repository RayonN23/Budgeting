import { Component, computed, input, model, output } from '@angular/core';
import { FormValueControl } from '@angular/forms/signals';

const MOST_IN_A_ROW = 3;

let nextId = 0;

export interface Choice<T extends string> {
  readonly value: T;
  readonly label: string;
}

/** Two to four choices side by side. They are radio buttons, so the arrow keys work. */
@Component({
  selector: 'app-choice-group',
  template: `
    <fieldset class="choices" [class.choices--many]="isMany()">
      <legend class="visually-hidden">{{ legend() }}</legend>
      @for (choice of choices(); track choice.value) {
        <label class="choices__item">
          <input
            type="radio"
            [name]="groupName"
            [value]="choice.value"
            [checked]="choice.value === value()"
            (change)="value.set(choice.value)"
            (blur)="touch.emit()"
          />
          <span>{{ choice.label }}</span>
        </label>
      }
    </fieldset>
  `,
})
export class ChoiceGroup<T extends string> implements FormValueControl<T> {
  readonly value = model.required<T>();
  readonly touch = output<void>();
  readonly legend = input.required<string>();
  readonly choices = input.required<readonly Choice<T>[]>();

  protected readonly isMany = computed(() => this.choices().length > MOST_IN_A_ROW);
  protected readonly groupName = `choices-${nextId++}`;
}

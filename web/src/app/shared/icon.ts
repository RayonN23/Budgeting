import { Component, computed, input } from '@angular/core';

// Path data from Lucide (https://lucide.dev), ISC License, copyright (c) 2026 Lucide Icons and Contributors.
// Icons that come from Feather are under the MIT License, copyright (c) 2013-present Cole Bemis.
const PATHS = {
  alert: ['M12 8v4', 'M12 16h.01', 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20Z'],
  check: ['M20 6 9 17l-5-5'],
  'chevron-left': ['m15 18-6-6 6-6'],
  'chevron-right': ['m9 18 6-6-6-6'],
  menu: ['M4 5h16', 'M4 12h16', 'M4 19h16'],
  plus: ['M5 12h14', 'M12 5v14'],
  search: ['m21 21-4.34-4.34', 'M11 3a8 8 0 1 0 0 16 8 8 0 0 0 0-16Z'],
  user: ['M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2', 'M12 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8Z'],
  x: ['M18 6 6 18', 'm6 6 12 12'],
} as const satisfies Record<string, readonly string[]>;

export type IconName = keyof typeof PATHS;

/** Always decoration: the control or the text beside it says what it means. */
@Component({
  selector: 'app-icon',
  template: `
    <svg viewBox="0 0 24 24" aria-hidden="true">
      @for (path of paths(); track path) {
        <path [attr.d]="path" />
      }
    </svg>
  `,
  host: { class: 'icon' },
})
export class Icon {
  readonly name = input.required<IconName>();

  protected readonly paths = computed(() => PATHS[this.name()]);
}

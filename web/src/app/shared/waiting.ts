import { Component, computed, input } from '@angular/core';
import { LiveData } from '../core/live-data';

/** Stands in for data that isn't here yet: a skeleton while it loads, or what went wrong and a way on. */
@Component({
  selector: 'app-waiting',
  template: `
    @if (data().failed()) {
      <div class="notice" role="alert">
        <p>{{ what() }} could not be loaded. Check that the server is running.</p>
        <button type="button" class="button" (click)="data().retry()">Try again</button>
      </div>
    } @else {
      <div class="skeleton" role="status" [attr.aria-label]="'Loading ' + what().toLowerCase()">
        @for (row of placeholders(); track row) {
          <span class="skeleton__row"></span>
        }
      </div>
    }
  `,
})
export class Waiting {
  readonly data = input.required<LiveData<unknown>>();
  readonly what = input.required<string>();
  readonly rows = input(5);

  protected readonly placeholders = computed(() => Array.from({ length: this.rows() }, (_, row) => row));
}

import { httpResource } from '@angular/common/http';
import { computed, effect, inject, Injectable, linkedSignal, signal, Signal, untracked } from '@angular/core';

/** Tells every open page that something was saved. */
@Injectable({ providedIn: 'root' })
export class Changes {
  private readonly saves = signal(0);

  readonly count = this.saves.asReadonly();

  announce(): void {
    this.saves.update((count) => count + 1);
  }
}

export interface LiveData<T> {
  /** Undefined until the first answer. While newer data loads, the last answer stays. */
  readonly value: Signal<T | undefined>;
  /** True when the last request got no usable answer. */
  readonly failed: Signal<boolean>;
  readonly isLoading: Signal<boolean>;
  retry(): void;
}

/** Loads from an API address, and again whenever the address changes or something is saved. */
export function liveData<T>(url: () => string | undefined): LiveData<T> {
  const resource = httpResource<T>(url);
  const changes = inject(Changes);
  let seen = changes.count();
  effect(() => {
    const count = changes.count();
    if (count !== seen) {
      seen = count;
      untracked(() => resource.reload());
    }
  });
  const value = linkedSignal<T | undefined, T | undefined>({
    source: () => (resource.hasValue() ? resource.value() : undefined),
    computation: (latest, previous) => latest ?? previous?.value,
  });
  return {
    value: value.asReadonly(),
    failed: computed(() => resource.status() === 'error'),
    isLoading: resource.isLoading,
    retry: () => resource.reload(),
  };
}

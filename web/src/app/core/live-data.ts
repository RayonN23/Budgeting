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
  /** Undefined until the first answer. While the same address loads again, the last answer stays. */
  readonly value: Signal<T | undefined>;
  /** True when the last request got no usable answer. */
  readonly failed: Signal<boolean>;
  readonly isLoading: Signal<boolean>;
  retry(): void;
}

interface Answer<T> {
  readonly url: string | undefined;
  readonly latest: T | undefined;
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
  // What came from another address has to go, or last month's entries would show under this month's name.
  const value = linkedSignal<Answer<T>, T | undefined>({
    source: () => ({ url: url(), latest: resource.hasValue() ? resource.value() : undefined }),
    computation: ({ url, latest }, previous) => latest ?? (url === previous?.source.url ? previous?.value : undefined),
  });
  return {
    value: value.asReadonly(),
    failed: computed(() => resource.status() === 'error'),
    isLoading: resource.isLoading,
    retry: () => resource.reload(),
  };
}

/** Holds data back until what it needs is here too, such as the accounts that a list of investments belongs to. */
export function together<T>(data: LiveData<T>, ...needed: LiveData<unknown>[]): LiveData<T> {
  const all = [data, ...needed];
  return {
    value: computed(() => (needed.every((part) => part.value() !== undefined) ? data.value() : undefined)),
    failed: computed(() => all.some((part) => part.failed())),
    isLoading: computed(() => all.some((part) => part.isLoading())),
    retry: () => all.filter((part) => part.failed()).forEach((part) => part.retry()),
  };
}

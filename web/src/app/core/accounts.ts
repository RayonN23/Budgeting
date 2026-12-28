import { computed, Injectable } from '@angular/core';
import { Account, AccountKind, Categories } from './api-types';
import { liveData } from './live-data';

/**
 * The accounts and categories that most pages and forms need. The page frame provides it, so signing out
 * throws it away and nothing is left for the next person who signs in.
 */
@Injectable()
export class Accounts {
  readonly data = liveData<readonly Account[]>(() => '/api/accounts');
  readonly categories = liveData<Categories>(() => '/api/categories');

  readonly all = computed(() => this.data.value() ?? []);

  /** Where day-to-day money sits, which is the best first guess for a new entry. */
  readonly everyday = computed(() => this.ofKind('chequing')[0] ?? this.all()[0]);

  ofKind(...kinds: AccountKind[]): Account[] {
    return this.all().filter((account) => kinds.includes(account.kind));
  }

  nameOf(id: string | null): string {
    return this.all().find((account) => account.id === id)?.name ?? '';
  }
}

import { Component, DestroyRef, ElementRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { distinctUntilChanged, filter, map, skip } from 'rxjs';
import { Accounts } from '../core/accounts';
import { Dialogs } from '../core/dialogs';
import { Session } from '../core/session';
import { DialogHost } from '../dialogs/dialog-host';
import { Icon } from '../shared/icon';
import { Menu } from '../shared/menu';

const PAGES = [
  { path: '/', name: 'Overview' },
  { path: '/transactions', name: 'Transactions' },
  { path: '/pay-and-bills', name: 'Pay and bills' },
  { path: '/goals', name: 'Goals' },
  { path: '/investments', name: 'Investments' },
  { path: '/retirement', name: 'Retirement' },
  { path: '/accounts', name: 'Accounts' },
] as const;

/** The bar at the top and the page below it, for someone who is signed in. */
@Component({
  selector: 'app-shell',
  imports: [DialogHost, Icon, Menu, RouterLink, RouterLinkActive, RouterOutlet],
  providers: [Accounts],
  templateUrl: './shell.html',
  host: { '(keydown.escape)': 'isMenuOpen.set(false)' },
})
export class Shell {
  protected readonly dialogs = inject(Dialogs);
  protected readonly session = inject(Session);
  protected readonly pages = PAGES;
  protected readonly isMenuOpen = signal(false);

  private readonly router = inject(Router);
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');

  constructor() {
    // The page changes without a load, so focus would stay on the link. A new filter or month keeps it.
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        map((event) => event.urlAfterRedirects.split('?')[0]),
        distinctUntilChanged(),
        skip(1),
        takeUntilDestroyed(inject(DestroyRef)),
      )
      .subscribe(() => {
        this.isMenuOpen.set(false);
        this.main().nativeElement.focus({ preventScroll: true });
      });
  }

  protected async signOut(): Promise<void> {
    await this.session.signOut();
    await this.router.navigateByUrl('/sign-in');
  }
}

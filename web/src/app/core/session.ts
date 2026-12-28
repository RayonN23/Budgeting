import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { firstValueFrom, Observable } from 'rxjs';

interface SignedInUser {
  readonly email: string;
}

export interface Credentials {
  readonly email: string;
  readonly password: string;
}

const UNAUTHORIZED = 401;

@Injectable({ providedIn: 'root' })
export class Session {
  private readonly http = inject(HttpClient);
  private readonly user = signal<SignedInUser | null>(null);
  private restored?: Promise<void>;

  readonly current = this.user.asReadonly();

  /** Asks the server who the cookie belongs to. The app asks once, when it starts. */
  restore(): Promise<void> {
    this.restored ??= this.askServer();
    return this.restored;
  }

  signIn(credentials: Credentials): Promise<void> {
    return this.start(this.http.post<SignedInUser>('/api/auth/login', credentials));
  }

  createAccount(credentials: Credentials): Promise<void> {
    return this.start(this.http.post<SignedInUser>('/api/auth/register', credentials));
  }

  async signOut(): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/logout', null));
    this.user.set(null);
  }

  /** The server no longer accepts the cookie. */
  expire(): void {
    this.user.set(null);
  }

  private async start(request: Observable<SignedInUser>): Promise<void> {
    this.user.set(await firstValueFrom(request));
  }

  private async askServer(): Promise<void> {
    try {
      this.user.set(await firstValueFrom(this.http.get<SignedInUser>('/api/auth/me')));
    } catch (error) {
      if (!(error instanceof HttpErrorResponse && error.status === UNAUTHORIZED)) {
        // Not an answer about the user, so the next page asks again.
        this.restored = undefined;
      }
    }
  }
}

export const whenSignedIn: CanActivateFn = async (_route, state) => {
  const session = inject(Session);
  const router = inject(Router);
  await session.restore();
  return session.current()
    ? true
    : router.createUrlTree(['/sign-in'], { queryParams: state.url === '/' ? {} : { next: state.url } });
};

export const whenSignedOut: CanActivateFn = async () => {
  const session = inject(Session);
  const router = inject(Router);
  await session.restore();
  return session.current() ? router.createUrlTree(['/']) : true;
};

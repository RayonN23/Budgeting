import { Component, inject, input, signal } from '@angular/core';
import { form, FormRoot, required, TreeValidationResult } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { messagesFor } from '../core/saving';
import { Credentials, Session } from '../core/session';
import { whenComplete } from '../core/submission';
import { FIELD } from '../shared/field';
import { Entrance } from './entrance';

@Component({
  selector: 'app-sign-in',
  imports: [Entrance, FIELD, FormRoot, RouterLink],
  template: `
    <app-entrance heading="Sign in">
      <form class="entrance__form" [formRoot]="form">
        <app-field label="Email" [field]="form.email">
          <input type="email" autocomplete="username" autocapitalize="none" [formField]="form.email" />
        </app-field>
        <app-field label="Password" [field]="form.password">
          <input type="password" autocomplete="current-password" [formField]="form.password" />
        </app-field>
        @if (form().errors()[0]?.message; as message) {
          <p class="actions__error" role="alert">{{ message }}</p>
        }
        <button type="submit" class="button button--primary" [disabled]="form().submitting()">Sign in</button>
      </form>
      <p other>New here? <a routerLink="/create-account">Create an account</a></p>
    </app-entrance>
  `,
})
export class SignIn {
  /** The page that asked for signing in, from the address. */
  readonly next = input<string>();

  protected readonly model = signal<Credentials>({ email: '', password: '' });
  protected readonly form = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Enter your email' });
      required(path.password, { message: 'Enter your password' });
    },
    { submission: whenComplete(() => this.signIn()) },
  );

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  private async signIn(): Promise<TreeValidationResult> {
    try {
      await this.session.signIn(this.model());
    } catch (error) {
      return messagesFor(this.form, error);
    }
    await this.router.navigateByUrl(this.next() ?? '/');
    return undefined;
  }
}

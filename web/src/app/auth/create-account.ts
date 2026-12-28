import { Component, inject, signal } from '@angular/core';
import { email, form, FormRoot, minLength, required, TreeValidationResult } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { messagesFor } from '../core/saving';
import { Credentials, Session } from '../core/session';
import { whenComplete } from '../core/submission';
import { FIELD } from '../shared/field';
import { Entrance } from './entrance';

const SHORTEST_PASSWORD = 12;

@Component({
  selector: 'app-create-account',
  imports: [Entrance, FIELD, FormRoot, RouterLink],
  template: `
    <app-entrance heading="Create an account">
      <form class="entrance__form" [formRoot]="form">
        <app-field label="Email" [field]="form.email">
          <input type="email" autocomplete="username" autocapitalize="none" [formField]="form.email" />
        </app-field>
        <app-field label="Password" [hint]="passwordHint" [field]="form.password">
          <input type="password" autocomplete="new-password" [formField]="form.password" />
        </app-field>
        @if (form().errors()[0]?.message; as message) {
          <p class="actions__error" role="alert">{{ message }}</p>
        }
        <button type="submit" class="button button--primary" [disabled]="form().submitting()">Create account</button>
      </form>
      <p other>Already have one? <a routerLink="/sign-in">Sign in</a></p>
    </app-entrance>
  `,
})
export class CreateAccount {
  protected readonly passwordHint = `At least ${SHORTEST_PASSWORD} characters. A few words in a row work well`;

  protected readonly model = signal<Credentials>({ email: '', password: '' });
  protected readonly form = form(
    this.model,
    (path) => {
      required(path.email, { message: 'Enter your email' });
      email(path.email, { message: 'Enter an email address, such as name@example.com' });
      required(path.password, { message: 'Choose a password' });
      minLength(path.password, SHORTEST_PASSWORD, {
        message: `Use at least ${SHORTEST_PASSWORD} characters`,
      });
    },
    { submission: whenComplete(() => this.create()) },
  );

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  private async create(): Promise<TreeValidationResult> {
    try {
      await this.session.createAccount(this.model());
    } catch (error) {
      return messagesFor(this.form, error);
    }
    await this.router.navigateByUrl('/');
    return undefined;
  }
}

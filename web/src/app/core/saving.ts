import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { FieldTree, TreeValidationResult, ValidationError } from '@angular/forms/signals';
import { firstValueFrom, Observable } from 'rxjs';
import { Changes } from './live-data';

/** The body of an answer that refuses a request. https://www.rfc-editor.org/rfc/rfc9457 */
interface Problem {
  readonly title?: string;
  readonly errors?: Readonly<Record<string, readonly string[]>>;
}

const NO_ANSWER = 'The server did not answer. Check that it is running, then try again';
const NOT_SAVED = 'That could not be saved. Try again in a moment';

@Injectable({ providedIn: 'root' })
export class Saving {
  private readonly changes = inject(Changes);

  /** Sends the request and refreshes every open page. */
  async send<T>(request: Observable<T>): Promise<T> {
    const answer = await firstValueFrom(request);
    this.changes.announce();
    return answer;
  }

  /** Sends what a form holds. A refusal comes back as messages for the fields it is about. */
  async submit<T>(form: FieldTree<T>, request: Observable<unknown>): Promise<TreeValidationResult> {
    try {
      await this.send(request);
      return undefined;
    } catch (error) {
      return messagesFor(form, error);
    }
  }
}

/** The message for an error that has no form to show it in. The fallback is for one that explains nothing. */
export function messageOf(error: unknown, fallback = NOT_SAVED): string {
  if (!(error instanceof HttpErrorResponse)) {
    return fallback;
  }
  if (error.status === 0) {
    return NO_ANSWER;
  }
  const problem = error.error as Problem | null;
  const first = Object.values(problem?.errors ?? {})[0]?.[0];
  return first ?? problem?.title ?? fallback;
}

export function messagesFor<T>(form: FieldTree<T>, error: unknown): TreeValidationResult {
  const errors = error instanceof HttpErrorResponse ? (error.error as Problem | null)?.errors : undefined;
  if (!errors) {
    return { kind: 'server', message: messageOf(error) };
  }
  const fields = form as unknown as Readonly<Record<string, FieldTree<unknown> | undefined>>;
  return Object.entries(errors).map(([name, [message]]): ValidationError.WithOptionalFieldTree => {
    const field = fields[name];
    return field ? { kind: 'server', message, fieldTree: field } : { kind: 'server', message };
  });
}

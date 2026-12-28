import { HttpClient } from '@angular/common/http';
import { Directive, inject, signal, viewChild } from '@angular/core';
import { FieldTree, TreeValidationResult } from '@angular/forms/signals';
import { Observable } from 'rxjs';
import { Dialogs } from '../core/dialogs';
import { messageOf, Saving } from '../core/saving';
import { Modal } from '../shared/modal';

/** What every form over a page does the same way: save or delete, then close once that has worked. */
@Directive()
export abstract class FormDialog {
  protected readonly dialogs = inject(Dialogs);
  protected readonly modal = viewChild.required(Modal);

  /** Why something could not be deleted. Problems with saving are part of the form. */
  protected readonly problem = signal('');

  protected readonly http = inject(HttpClient);
  protected readonly saving = inject(Saving);

  /** Sends the request, then closes. The form stays open on a problem. */
  protected async save<T>(form: FieldTree<T>, request: Observable<unknown>): Promise<TreeValidationResult> {
    const problems = await this.saving.submit(form, request);
    if (!problems) {
      this.modal().close();
    }
    return problems;
  }

  /** Adds to a list such as /api/goals, or changes the one with the id. */
  protected put(list: string, id: string | undefined, body: unknown): Observable<unknown> {
    return id ? this.http.put(`${list}/${id}`, body) : this.http.post(list, body);
  }

  protected async remove(address: string): Promise<void> {
    try {
      await this.saving.send(this.http.delete(address));
      this.modal().close();
    } catch (error) {
      this.problem.set(messageOf(error));
    }
  }
}

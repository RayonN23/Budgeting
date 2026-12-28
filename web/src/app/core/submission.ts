import { FieldTree, TreeValidationResult } from '@angular/forms/signals';

export interface Submission<T> {
  readonly action: (form: FieldTree<T>) => Promise<TreeValidationResult>;
  readonly onInvalid: (form: FieldTree<T>) => void;
}

/** Runs the action when a form is complete, and otherwise takes the user to the first field to fix. */
export function whenComplete<T>(action: Submission<T>['action']): Submission<T> {
  return { action, onInvalid: (form) => form().errorSummary()[0]?.fieldTree().focusBoundControl() };
}

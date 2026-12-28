import { ImportRow, PreviewRow } from '../core/api-types';

/** A row of the file with what the user decided about it. */
export interface ChosenRow extends PreviewRow {
  readonly isChosen: boolean;
}

/** New rows are ticked. A row that may already be recorded waits for the user to say so. */
export function withFirstChoice(rows: readonly PreviewRow[]): ChosenRow[] {
  return rows.map((row) => ({ ...row, isChosen: row.status === 'new' }));
}

export function changeRow(rows: readonly ChosenRow[], key: string, change: Partial<ChosenRow>): ChosenRow[] {
  return rows.map((row) => (row.key === key ? { ...row, ...change } : row));
}

/** An imported row can't be ticked, so this leaves it alone. */
export function chooseAll(rows: readonly ChosenRow[], isChosen: boolean): ChosenRow[] {
  return rows.map((row) => (row.status === 'imported' ? row : { ...row, isChosen }));
}

export function toImport(rows: readonly ChosenRow[]): ImportRow[] {
  return rows
    .filter((row) => row.isChosen)
    .map(({ date, description, amount, category, key }) => ({ date, description, amount, category, key }));
}

import { PreviewRow } from '../core/api-types';
import { changeRow, chooseAll, toImport, withFirstChoice } from './import-rows';

const NEW = rowOf('new');
const IMPORTED = rowOf('imported');
const MAYBE = rowOf('maybeRecorded');

describe('the rows of a statement', () => {
  it('ticks only the rows that are new', () => {
    expect(withFirstChoice([NEW, IMPORTED, MAYBE]).map((row) => row.isChosen)).toEqual([true, false, false]);
  });

  it('never ticks a row that was imported before', () => {
    const rows = chooseAll(withFirstChoice([NEW, IMPORTED, MAYBE]), true);

    expect(rows.map((row) => row.isChosen)).toEqual([true, false, true]);
  });

  it('sends the ticked rows with the category the user chose', () => {
    const rows = changeRow(withFirstChoice([NEW, MAYBE]), 'new', { category: 'Dining' });

    expect(toImport(rows)).toEqual([
      { date: '2026-12-20', description: 'new', amount: -5, category: 'Dining', key: 'new' },
    ]);
  });
});

function rowOf(status: PreviewRow['status']): PreviewRow {
  return { date: '2026-12-20', description: status, amount: -5, category: 'Other', key: status, status };
}

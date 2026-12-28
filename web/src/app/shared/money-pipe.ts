import { Pipe, PipeTransform } from '@angular/core';
import { formatChange, formatDollars, formatMoney } from '../core/money';

type MoneyStyle = 'cents' | 'dollars' | 'change';

const FORMATS: Readonly<Record<MoneyStyle, (amount: number) => string>> = {
  cents: formatMoney,
  dollars: formatDollars,
  change: formatChange,
};

@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  transform(amount: number, style: MoneyStyle = 'cents'): string {
    return FORMATS[style](amount);
  }
}

import { Pipe, PipeTransform } from '@angular/core';
import { formatNumber } from '../core/money';

/** A plain number, such as how many shares there are. */
@Pipe({ name: 'amount' })
export class AmountPipe implements PipeTransform {
  transform(value: number): string {
    return formatNumber(value);
  }
}

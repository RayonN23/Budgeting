import { Pipe, PipeTransform } from '@angular/core';
import { formatMonth } from '../core/dates';

@Pipe({ name: 'month' })
export class MonthPipe implements PipeTransform {
  transform(month: string): string {
    return formatMonth(month);
  }
}

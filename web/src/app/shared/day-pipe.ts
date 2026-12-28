import { Pipe, PipeTransform } from '@angular/core';
import { formatDay, formatLongDay, formatWeekday } from '../core/dates';

type DayStyle = 'short' | 'weekday' | 'long';

const FORMATS: Readonly<Record<DayStyle, (day: string) => string>> = {
  short: formatDay,
  weekday: formatWeekday,
  long: formatLongDay,
};

@Pipe({ name: 'day' })
export class DayPipe implements PipeTransform {
  transform(day: string, style: DayStyle = 'short'): string {
    return FORMATS[style](day);
  }
}

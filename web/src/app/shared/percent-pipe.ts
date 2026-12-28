import { Pipe, PipeTransform } from '@angular/core';
import { formatPercent } from '../core/money';

@Pipe({ name: 'percent' })
export class PercentPipe implements PipeTransform {
  transform(percent: number, style: 'plain' | 'change' = 'plain'): string {
    const text = formatPercent(percent);
    return style === 'change' && percent > 0 ? `+${text}` : text;
  }
}

import { Pipe, PipeTransform } from '@angular/core';
import { formatPrice } from './format';

@Pipe({ name: 'price' })
export class PricePipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return formatPrice(value);
  }
}

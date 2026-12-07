import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'stockStatus',
  standalone: true
})
export class StockStatusPipe implements PipeTransform {
  transform(quantity: number): string {
    if (quantity <= 0) return 'Out of stock';
    if (quantity <= 5) return 'Low stock';
    return 'In stock';
  }
}

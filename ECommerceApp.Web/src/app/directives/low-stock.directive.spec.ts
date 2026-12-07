import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LowStockDirective } from './low-stock.directive';

@Component({
  standalone: true,
  imports: [LowStockDirective],
  template: '<div [appLowStock]="quantity">Product</div>'
})
class TestHostComponent {
  quantity = 3;
}

describe('LowStockDirective', () => {
  it('should highlight a product with low stock', () => {
    const fixture = TestBed.createComponent(TestHostComponent);

    fixture.detectChanges();

    const element = fixture.nativeElement.querySelector('div');

    expect(element.style.border).toBe('2px solid rgb(245, 158, 11)');
    expect(element.getAttribute('title')).toBe('This product has low stock');
  });

  it('should remove highlighting when stock is above five', () => {
    const fixture = TestBed.createComponent(TestHostComponent);

    fixture.componentInstance.quantity = 10;
    fixture.detectChanges();

    const element = fixture.nativeElement.querySelector('div');

    expect(element.style.border).toBe('');
    expect(element.getAttribute('title')).toBeNull();
  });

  it('should highlight a product with zero stock', () => {
    const fixture = TestBed.createComponent(TestHostComponent);

    fixture.componentInstance.quantity = 0;
    fixture.detectChanges();

    const element = fixture.nativeElement.querySelector('div');

    expect(element.getAttribute('title')).toBe('This product has low stock');
  });
});

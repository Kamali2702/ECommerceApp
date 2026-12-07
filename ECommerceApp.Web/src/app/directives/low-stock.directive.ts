import {
  Directive,
  ElementRef,
  Renderer2,
  input,
  OnChanges,
  inject
} from '@angular/core';

@Directive({
  selector: '[appLowStock]',
  standalone: true
})
export class LowStockDirective implements OnChanges {
  readonly appLowStock = input(0);

  private readonly element = inject(ElementRef<HTMLElement>);
  private readonly renderer = inject(Renderer2);

  ngOnChanges(): void {
    const isLowStock = this.appLowStock() <= 5;

    if (isLowStock) {
      this.renderer.setStyle(
        this.element.nativeElement,
        'border',
        '2px solid #f59e0b'
      );
      this.renderer.setAttribute(
        this.element.nativeElement,
        'title',
        'This product has low stock'
      );
    } else {
      this.renderer.removeStyle(this.element.nativeElement, 'border');
      this.renderer.removeAttribute(this.element.nativeElement, 'title');
    }
  }
}

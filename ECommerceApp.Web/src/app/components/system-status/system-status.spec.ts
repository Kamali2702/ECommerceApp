import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ProductService } from '../../services/product.service';
import { SystemStatusComponent } from './system-status';

describe('SystemStatusComponent', () => {
  let productServiceMock: { checkHealth: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    productServiceMock = {
      checkHealth: vi.fn().mockReturnValue(of({ status: 'Healthy', database: 'Connected' })),
    };

    await TestBed.configureTestingModule({
      imports: [SystemStatusComponent],
      providers: [{ provide: ProductService, useValue: productServiceMock }],
    }).compileComponents();
  });

  it('should display healthy SQL Server status', async () => {
    const fixture = TestBed.createComponent(SystemStatusComponent);
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.badge.healthy')?.textContent).toContain('Healthy');
    expect(compiled.querySelector('.badge.healthy')?.textContent).toContain('Connected');
  });

  it('should display error message when health check fails', async () => {
    productServiceMock.checkHealth.mockReturnValue(throwError(() => new Error('Down')));

    const fixture = TestBed.createComponent(SystemStatusComponent);
    await fixture.whenStable();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('.badge.error')?.textContent).toContain('health check failed');
  });
});

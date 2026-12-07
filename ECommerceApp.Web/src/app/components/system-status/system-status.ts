import { Component, OnInit, inject, signal } from '@angular/core';
import { HealthStatus } from '../../models/product.model';
import { ProductService } from '../../services/product.service';

@Component({
  selector: 'app-system-status',
  imports: [],
  templateUrl: './system-status.html',
  styleUrl: './system-status.css',
})
export class SystemStatusComponent implements OnInit {
  private readonly productService = inject(ProductService);

  readonly health = signal<HealthStatus | null>(null);
  readonly isChecking = signal(false);
  readonly errorMessage = signal<string | null>(null);

  ngOnInit(): void {
    this.refreshStatus();
  }

  refreshStatus(): void {
    this.isChecking.set(true);
    this.errorMessage.set(null);

    this.productService.checkHealth().subscribe({
      next: (result) => {
        this.health.set(result);
        this.isChecking.set(false);
      },
      error: () => {
        this.health.set(null);
        this.errorMessage.set('API or SQL Server health check failed.');
        this.isChecking.set(false);
      },
    });
  }
}

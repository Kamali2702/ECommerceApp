import { CurrencyPipe } from '@angular/common';
import { DOCUMENT } from '@angular/common';
import {
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { DashboardService } from '../../services/dashboard.service';
import { DashboardSummary } from '../../models/dashboard.model';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [RouterLink, CurrencyPipe],
  templateUrl: './admin-dashboard.html',
  styleUrl: './admin-dashboard.css',
})
export class AdminDashboard {
  readonly authService = inject(AuthService);

  private readonly dashboardService = inject(DashboardService);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  readonly summary = signal<DashboardSummary | null>(null);
  readonly loading = signal(true);
  readonly errorMessage = signal('');

  readonly hasLowStock = computed(
    () => (this.summary()?.lowStockProducts ?? 0) > 0
  );

  readonly stockAlertMessage = computed(() => {
    const count = this.summary()?.lowStockProducts ?? 0;

    return count === 1
      ? '1 product needs stock attention.'
      : `${count} products need stock attention.`;
  });

  private readonly originalDocumentTitle = this.document.title;

  constructor() {
    effect(() => {
      const lowStockCount = this.summary()?.lowStockProducts ?? 0;

      this.document.title =
        lowStockCount > 0
          ? `Admin Dashboard (${lowStockCount} low-stock)`
          : 'Admin Dashboard';
    });

    this.destroyRef.onDestroy(() => {
      this.document.title = this.originalDocumentTitle;
    });

    this.loadDashboard();
  }

  loadDashboard(): void {
    this.loading.set(true);
    this.errorMessage.set('');

    this.dashboardService.getSummary().subscribe({
      next: (data) => {
        this.summary.set(data);
        this.loading.set(false);
      },
      error: () => {
        this.errorMessage.set(
          'Unable to load dashboard information. Please try again.'
        );
        this.loading.set(false);
      },
    });
  }
}

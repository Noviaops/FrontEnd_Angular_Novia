import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { DemoDataService } from '../../core/services/demo-data.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { DashboardProduct, DashboardSummary, MonthlySales, Transaction } from '../../core/models/borahae.models';
import { NotificationService } from '../../core/services/notification.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, CurrencyPipe, DatePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss',
})
export class Dashboard implements OnInit {
  readonly demo = inject(DemoDataService);
  private readonly api = inject(ApiDataService);
  private readonly notifications = inject(NotificationService);
  readonly apiMode = environment.dataSource === 'api';
  readonly apiSummary = signal<DashboardSummary | null>(null);
  readonly apiSales = signal<MonthlySales[]>([]);
  readonly apiTransactions = signal<Transaction[]>([]);
  readonly apiPopularProducts = signal<DashboardProduct[]>([]);
  readonly loading = signal(false);
  readonly stats = computed(() => ({
    news: this.demo.news.length,
    products: this.apiMode ? this.apiSummary()?.totalProducts ?? 0 : this.demo.products().length,
    stock: this.apiMode ? this.apiSummary()?.totalStock ?? 0 : this.demo.products().reduce((total, product) => total + product.stock, 0),
    transactions: this.apiMode ? this.apiSummary()?.totalTransactions ?? 0 : this.demo.transactions().length,
    users: this.apiMode ? this.apiSummary()?.totalUsers ?? 0 : this.demo.users().length,
  }));
  readonly monthlySales = computed(() => {
    if (this.apiMode) {
      const max = Math.max(...this.apiSales().map(month => month.total), 1);
      return this.apiSales().map(month => {
        const date = new Date(month.year, month.month - 1, 1);
        return {
          label: new Intl.DateTimeFormat('en', { month: 'short' }).format(date),
          total: month.total,
          height: Math.max(month.total ? 12 : 4, Math.round((month.total / max) * 100)),
        };
      });
    }
    const now = new Date();
    const months = Array.from({ length: 6 }, (_, index) => new Date(now.getFullYear(), now.getMonth() - 5 + index, 1));
    const totals = months.map((month) => this.demo.transactions()
      .filter((transaction) => {
        const date = new Date(`${transaction.date}T00:00:00`);
        return date.getFullYear() === month.getFullYear() && date.getMonth() === month.getMonth();
      })
      .reduce((sum, transaction) => sum + transaction.total, 0));
    const max = Math.max(...totals, 1);
    return months.map((month, index) => ({
      label: new Intl.DateTimeFormat('en', { month: 'short' }).format(month),
      total: totals[index],
      height: Math.max(totals[index] ? 12 : 4, Math.round((totals[index] / max) * 100)),
    }));
  });
  readonly chartSummary = computed(() => this.monthlySales()
    .map((month) => `${month.label}: ${new Intl.NumberFormat('id-ID', { style: 'currency', currency: 'IDR', maximumFractionDigits: 0 }).format(month.total)}`)
    .join(', '));
  readonly recentTransactions = computed(() => [...this.demo.transactions()]
    .sort((a, b) => b.date.localeCompare(a.date))
    .slice(0, 4));
  readonly popularProducts = computed(() => {
    if (this.apiMode) {
      return this.apiPopularProducts();
    }
    const quantities = new Map<string, number>();
    for (const transaction of this.demo.transactions()) {
      quantities.set(transaction.product, (quantities.get(transaction.product) ?? 0) + transaction.quantity);
    }
    return [...this.demo.products()]
      .map((product) => ({ ...product, sold: quantities.get(product.name) ?? 0 }))
      .sort((a, b) => b.sold - a.sold)
      .slice(0, 3);
  });
  readonly upcomingEvents = computed(() => this.demo.events
    .filter((event) => new Date(`${event.date}T23:59:59`) >= new Date())
    .sort((a, b) => a.date.localeCompare(b.date)));

  readonly activityTransactions = computed(() => this.apiMode
    ? [...this.apiTransactions()].sort((a, b) => b.date.localeCompare(a.date)).slice(0, 4)
    : this.recentTransactions());

  ngOnInit(): void {
    if (!this.apiMode) return;
    this.loading.set(true);
    this.api.getDashboardSummary().subscribe({
      next: value => { this.apiSummary.set(value); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.notifications.error(`Dashboard summary could not be loaded (HTTP ${error.status || 'network error'}).`);
      },
    });
    this.api.getSalesSummary().subscribe({
      next: value => this.apiSales.set(value),
      error: error => this.notifications.error(`Sales chart could not be loaded (HTTP ${error.status || 'network error'}).`),
    });
    this.api.getRecentTransactions().subscribe({
      next: value => this.apiTransactions.set(value),
      error: error => this.notifications.error(`Recent transactions could not be loaded (HTTP ${error.status || 'network error'}).`),
    });
    this.api.getPopularProducts().subscribe({
      next: value => this.apiPopularProducts.set(value),
      error: error => this.notifications.error(`Popular products could not be loaded (HTTP ${error.status || 'network error'}).`),
    });
  }
}

import { Component, OnInit, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { DemoDataService } from '../../core/services/demo-data.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { Transaction } from '../../core/models/borahae.models';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-sales-history',
  imports: [CurrencyPipe],
  templateUrl: './sales-history.html',
  styleUrl: './sales-history.scss',
})
export class SalesHistory implements OnInit {
  private readonly demo = inject(DemoDataService);
  private readonly api = inject(ApiDataService);
  private readonly notifications = inject(NotificationService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly transactions = this.apiMode ? signal<Transaction[]>([]) : this.demo.transactions;
  readonly search = signal('');
  readonly status = signal('All');
  readonly dateFrom = signal('');
  readonly dateTo = signal('');
  readonly sortKey = signal<'number' | 'buyer' | 'product' | 'total' | 'date' | 'status'>('date');
  readonly sortDirection = signal<'asc' | 'desc'>('desc');
  readonly page = signal(1);
  readonly pageSize = 10;
  readonly lastPage = signal(1);
  readonly totalRecords = signal(0);

  ngOnInit(): void {
    if (this.apiMode) this.reload();
  }

  reload(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getPagedSales({
      search: this.search(),
      status: this.status(),
      from: this.dateFrom(),
      to: this.dateTo(),
      page: this.page(),
      perPage: this.pageSize,
      sort: this.sortKey(),
      sortDirection: this.sortDirection(),
    }).subscribe({
      next: result => {
        this.transactions.set(result.items);
        this.totalRecords.set(result.total);
        this.lastPage.set(result.lastPage);
        this.page.set(result.page);
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.loadError.set(`Sales history could not be loaded (HTTP ${error.status || 'network error'}).`);
        this.notifications.error(this.loadError());
      },
    });
  }

  get filtered(): Transaction[] {
    if (this.apiMode) return this.transactions();
    const term = this.search().trim().toLowerCase();
    const filtered = this.transactions().filter(item =>
      (!term || item.number.toLowerCase().includes(term) || item.buyer.toLowerCase().includes(term) || item.product.toLowerCase().includes(term)) &&
      (this.status() === 'All' || item.status === this.status()) &&
      (!this.dateFrom() || item.date >= this.dateFrom()) &&
      (!this.dateTo() || item.date <= this.dateTo()));
    const key = this.sortKey();
    const direction = this.sortDirection() === 'asc' ? 1 : -1;
    return [...filtered].sort((a, b) => {
      const av = a[key];
      const bv = b[key];
      if (typeof av === 'number' && typeof bv === 'number') return (av - bv) * direction;
      return String(av ?? '').localeCompare(String(bv ?? '')) * direction;
    });
  }
  get paged(): Transaction[] {
    if (this.apiMode) return this.transactions();
    const start = (this.page() - 1) * this.pageSize;
    return this.filtered.slice(start, start + this.pageSize);
  }
  get pageCount(): number { return this.apiMode ? this.lastPage() : Math.max(1, Math.ceil(this.filtered.length / this.pageSize)); }
  setPage(value: number): void {
    this.page.set(Math.max(1, Math.min(this.pageCount, value)));
    if (this.apiMode) this.reload();
  }
  setSort(key: 'number' | 'buyer' | 'product' | 'total' | 'date' | 'status'): void {
    if (this.sortKey() === key) this.sortDirection.set(this.sortDirection() === 'asc' ? 'desc' : 'asc');
    else { this.sortKey.set(key); this.sortDirection.set('asc'); }
    this.page.set(1);
    if (this.apiMode) this.reload();
  }

  setSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.reload();
  }
  setStatus(event: Event): void {
    this.status.set((event.target as HTMLSelectElement).value);
    this.page.set(1);
    if (this.apiMode) this.reload();
  }
  setDateFrom(event: Event): void {
    this.dateFrom.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.reload();
  }
  setDateTo(event: Event): void {
    this.dateTo.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.reload();
  }
}

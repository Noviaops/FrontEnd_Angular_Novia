import { Injectable, effect, inject, signal } from '@angular/core';
import { ArmyTodo, DemoEvent, DemoNewsItem, Product, StayListing, Transaction } from '../models/borahae.models';
import { StorageStatusService } from './storage-status.service';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class DemoDataService {
  private readonly storageStatus = inject(StorageStatusService);
  private readonly demoMode = environment.dataSource === 'demo';
  readonly products = signal<Product[]>(this.loadForMode('borahae.products', [
    { id: 1, name: 'ARIRANG Lightstick', category: 'Lightstick', description: 'Sample ARIRANG fan lightstick.', price: 850000, stock: 42, status: 'In stock' },
    { id: 2, name: 'Proof Edition Album', category: 'Album', description: 'Anthology sample merchandise listing.', price: 420000, stock: 18, status: 'In stock' },
    { id: 3, name: 'Jungkook Photocard', category: 'Photocard', description: 'Unofficial fan collectible sample.', price: 95000, stock: 0, status: 'Sold out' },
    { id: 4, name: 'Purple Universe Hoodie', category: 'Clothing', description: 'Community fanwear sample.', price: 675000, stock: 5, status: 'Low stock' },
  ]));

  readonly transactions = signal<Transaction[]>(this.loadForMode('borahae.transactions', [
    { id: 1, number: 'TRX-24001', buyer: 'Sinta Maharani', product: 'ARIRANG Lightstick', quantity: 2, total: 1700000, date: '2026-11-22', status: 'Paid' },
    { id: 2, number: 'TRX-24002', buyer: 'Dimas Pratama', product: 'Proof Edition Album', quantity: 1, total: 420000, date: '2026-11-21', status: 'Pending' },
    { id: 3, number: 'TRX-24003', buyer: 'Ayu Larasati', product: 'Purple Universe Hoodie', quantity: 1, total: 675000, date: '2026-11-20', status: 'Paid' },
  ]));

  readonly todos = signal<ArmyTodo[]>(this.loadForMode('borahae.todos', [
    { id: 1, title: 'Prepare the birthday fan project', category: 'Fan Project', done: false },
    { id: 2, title: 'Coordinate the ARIRANG streaming party', category: 'Streaming', done: true },
    { id: 3, title: 'Plan concert travel checklist', category: 'Concert', done: false },
  ]));

  readonly stays = signal<StayListing[]>(this.loadForMode('borahae.stays', [
    { id: 1, name: 'Purple House Jakarta', city: 'Jakarta', area: 'Central Jakarta', checkIn: '2027-03-12', checkOut: '2027-03-15', capacity: 4, price: 450000, description: 'Demo community stay listing for concert fans.', contact: 'Sample: purplehouse@example.com', available: true },
  ]));

  readonly users = signal(this.loadForMode('borahae.users', [
    { name: 'Sinta Maharani', email: 'sinta@example.com', role: 'Community Admin', status: 'Active' },
    { name: 'Dimas Pratama', email: 'dimas@example.com', role: 'ARMY Member', status: 'Active' },
    { name: 'Ayu Larasati', email: 'ayu@example.com', role: 'Moderator', status: 'Active' },
  ]));

  readonly privileges = signal(this.loadForMode('borahae.privileges', [
    { name: 'Community Admin', dashboard: true, products: true, sales: true, users: true, menus: true, privileges: true },
    { name: 'Moderator', dashboard: true, products: true, sales: true, users: false, menus: false, privileges: false },
    { name: 'ARMY Member', dashboard: true, products: true, sales: false, users: false, menus: false, privileges: false },
  ]));

  readonly news: DemoNewsItem[] = [
    { id: 1, category: 'ALBUM CORNER', title: 'ARIRANG release collection', summary: 'Explore the concept and sample edition information.', publishedAt: '2026-11-23' },
    { id: 2, category: 'COMMUNITY', title: 'ARMY fan project checklist', summary: 'Coordinate community activities and streaming parties.', publishedAt: '2026-11-22' },
  ];

  readonly events: DemoEvent[] = [
    { id: 1, title: 'Purple Hour Meetup', category: 'COMMUNITY GATHERING', city: 'Jakarta', date: '2027-03-12' },
  ];

  constructor() {
    if (!this.demoMode) return;
    effect(() => this.save('borahae.products', this.products()));
    effect(() => this.save('borahae.transactions', this.transactions()));
    effect(() => this.save('borahae.todos', this.todos()));
    effect(() => this.save('borahae.stays', this.stays()));
    effect(() => this.save('borahae.users', this.users()));
    effect(() => this.save('borahae.privileges', this.privileges()));
  }

  private loadForMode<T>(key: string, fallback: T[]): T[] {
    return this.demoMode ? this.load(key, fallback) : [];
  }

  private load<T>(key: string, fallback: T[]): T[] {
    try {
      const value = localStorage.getItem(key);
      if (!value) return fallback;
      const parsed: unknown = JSON.parse(value);
      if (Array.isArray(parsed)) return parsed as T[];
      throw new Error('Stored content is not an array.');
    } catch (error) {
      this.storageStatus.setError(key, `Local demo data for "${key}" could not be loaded: ${this.errorMessage(error)}`);
      return fallback;
    }
  }

  private save(key: string, value: unknown): void {
    try {
      localStorage.setItem(key, JSON.stringify(value));
      this.storageStatus.setError(key, null);
    } catch (error) {
      this.storageStatus.setError(key, `Local demo data "${key}" could not be saved: ${this.errorMessage(error)}`);
    }
  }

  private errorMessage(error: unknown): string {
    return error instanceof Error ? error.message : 'Browser storage is unavailable.';
  }
}

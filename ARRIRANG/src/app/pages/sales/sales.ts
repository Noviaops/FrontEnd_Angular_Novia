import { Component, OnInit, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators, FormArray } from '@angular/forms';
import { inject } from '@angular/core';
import { DemoDataService } from '../../core/services/demo-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { Product, Transaction } from '../../core/models/borahae.models';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-sales',
  imports: [CurrencyPipe, ReactiveFormsModule],
  templateUrl: './sales.html',
  styleUrl: './sales.scss',
})
export class Sales implements OnInit {
  readonly demo = inject(DemoDataService);
  readonly notifications = inject(NotificationService);
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiDataService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly transactions = this.apiMode ? signal<Transaction[]>([]) : this.demo.transactions;
  readonly search = signal('');
  readonly status = signal('All');
  readonly dateFrom = signal('');
  readonly dateTo = signal('');
  readonly products = this.apiMode ? signal<Product[]>([]) : this.demo.products;
  readonly detail = signal<Transaction | null>(null);
  readonly modalOpen = signal(false);
  readonly editingId = signal<number | null>(null);
  readonly selectedIds = signal<number[]>([]);
  readonly sortKey = signal<'number' | 'buyer' | 'product' | 'quantity' | 'total' | 'date' | 'status'>('date');
  readonly sortDirection = signal<'asc' | 'desc'>('desc');
  readonly page = signal(1);
  readonly pageSize = 10;
  readonly totalRecords = signal(0);
  readonly lastPage = signal(1);
  readonly fb = inject(FormBuilder);
  readonly form = this.fb.nonNullable.group({
    buyer: ['', [Validators.required, Validators.minLength(3)]],
    status: ['Pending', Validators.required],
    items: this.fb.nonNullable.array([
      this.fb.nonNullable.group({
        category: ['', Validators.required],
        productId: [0, [Validators.required, Validators.min(1)]],
        quantity: [1, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
      }),
    ]),
  });

  ngOnInit(): void {
    if (this.apiMode) this.loadData();
  }

  canManage(permission: string): boolean {
    return !this.apiMode || this.auth.hasPermission(permission);
  }

  loadData(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getProducts().subscribe({
      next: products => {
        this.products.set(products);
        this.loadSales();
      },
      error: error => this.failLoad(error),
    });
  }

  loadSales(): void {
    if (!this.apiMode) { this.loading.set(false); return; }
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
      error: error => this.failLoad(error),
    });
  }

  private failLoad(error: { status?: number }): void {
    this.loading.set(false);
    this.loadError.set(`Sales data could not be loaded (HTTP ${error.status || 'network error'}).`);
    this.notifications.error(this.loadError());
  }

  get filtered(): Transaction[] {
    if (this.apiMode) return this.transactions();
    const term = this.search().toLowerCase();
    const filtered = this.transactions().filter((item) =>
      (!term || item.number.toLowerCase().includes(term) || item.buyer.toLowerCase().includes(term)) &&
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

  get pageCount(): number {
    if (this.apiMode) return this.lastPage();
    return Math.max(1, Math.ceil(this.filtered.length / this.pageSize));
  }

  setPage(value: number): void {
    this.page.set(Math.max(1, Math.min(this.pageCount, value)));
    if (this.apiMode) this.loadSales();
  }

  setSort(key: 'number' | 'buyer' | 'product' | 'quantity' | 'total' | 'date' | 'status'): void {
    if (this.sortKey() === key) this.sortDirection.set(this.sortDirection() === 'asc' ? 'desc' : 'asc');
    else { this.sortKey.set(key); this.sortDirection.set('asc'); }
    this.page.set(1);
    if (this.apiMode) this.loadSales();
  }

  toggleSelection(id: number): void {
    this.selectedIds.update(ids => ids.includes(id) ? ids.filter(value => value !== id) : [...ids, id]);
  }

  togglePageSelection(): void {
    const visibleIds = this.paged.map(item => item.id);
    const allSelected = visibleIds.every(id => this.selectedIds().includes(id));
    this.selectedIds.update(ids => allSelected
      ? ids.filter(id => !visibleIds.includes(id))
      : [...new Set([...ids, ...visibleIds])]);
  }

  isPageSelected(): boolean {
    return this.paged.length > 0 && this.paged.every(item => this.selectedIds().includes(item.id));
  }

  bulkDelete(): void {
    const ids = this.selectedIds();
    if (!ids.length || !window.confirm(`Hapus ${ids.length} transaksi terpilih?`)) return;
    this.api.bulkDeleteSales(ids).subscribe({
      next: () => {
        this.transactions.update(items => items.filter(item => !ids.includes(item.id)));
        this.selectedIds.set([]);
        this.loadProducts();
        if (this.apiMode) this.loadSales();
        this.notifications.success(`${ids.length} transaksi berhasil dihapus.`);
      },
      error: error => this.notifications.error(`Bulk delete gagal (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
    });
  }

  setSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.loadSales();
  }
  setStatus(event: Event): void {
    this.status.set((event.target as HTMLSelectElement).value);
    this.page.set(1);
    if (this.apiMode) this.loadSales();
  }
  setDateFrom(event: Event): void {
    this.dateFrom.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.loadSales();
  }
  setDateTo(event: Event): void {
    this.dateTo.set((event.target as HTMLInputElement).value);
    this.page.set(1);
    if (this.apiMode) this.loadSales();
  }
  get previewSubtotal(): number {
    return this.itemRows.controls.reduce((subtotal, row) => {
      const productId = Number(row.get('productId')?.value ?? 0);
      const quantity = Number(row.get('quantity')?.value ?? 0);
      const product = this.products().find(item => item.id === productId);
      return subtotal + (product?.price ?? 0) * quantity;
    }, 0);
  }
  get previewPpn(): number {
    return Math.round((this.previewSubtotal * 0.025 + Number.EPSILON) * 100) / 100;
  }
  get previewTotal(): number { return Math.round((this.previewSubtotal + this.previewPpn) * 100) / 100; }
  get categories(): string[] { return [...new Set(this.products().map(product => product.category))]; }
  get itemRows(): FormArray {
    return this.form.controls.items;
  }
  productsByCategory(category: string): Product[] {
    return !category ? [] : this.products().filter(product => product.category === category);
  }
  setItemCategory(index: number, event: Event): void {
    const row = this.itemRows.at(index);
    row.get('category')?.setValue((event.target as HTMLSelectElement).value);
    row.get('productId')?.setValue(0);
  }
  addItem(): void {
    this.itemRows.push(this.fb.nonNullable.group({
      category: ['', Validators.required],
      productId: [0, [Validators.required, Validators.min(1)]],
      quantity: [1, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
    }));
  }
  removeItem(index: number): void {
    if (this.itemRows.length > 1) this.itemRows.removeAt(index);
  }
  itemSubtotal(index: number): number {
    const row = this.itemRows.at(index);
    const productId = Number(row.get('productId')?.value ?? 0);
    const quantity = Number(row.get('quantity')?.value ?? 0);
    const product = this.products().find(item => item.id === productId);
    return (product?.price ?? 0) * quantity;
  }
  itemCategory(index: number): string {
    return String(this.itemRows.at(index).get('category')?.value ?? '');
  }
  itemQuantityInvalid(index: number): boolean {
    const control = this.itemRows.at(index).get('quantity');
    return !!control?.touched && !!control.invalid;
  }
  openCreate(): void {
    this.editingId.set(null);
    this.form.reset({ buyer: '', status: 'Pending' });
    this.itemRows.clear();
    this.addItem();
    this.modalOpen.set(true);
  }
  openEdit(transaction: Transaction): void {
    this.editingId.set(transaction.id);
    this.form.reset({ buyer: transaction.buyer, status: transaction.status });
    this.itemRows.clear();
    const sourceItems = transaction.items?.length
      ? transaction.items
      : [{ productId: transaction.productId ?? 0, quantity: transaction.quantity }];
    for (const sourceItem of sourceItems) {
      const product = this.products().find(item => item.id === sourceItem.productId);
      this.itemRows.push(this.fb.nonNullable.group({
        category: [product?.category ?? '', Validators.required],
        productId: [sourceItem.productId, [Validators.required, Validators.min(1)]],
        quantity: [sourceItem.quantity, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
      }));
    }
    if (!this.itemRows.length) this.addItem();
    this.modalOpen.set(true);
  }
  deleteTransaction(id: number): void {
    if (!window.confirm('Hapus transaksi ini? Riwayat Sales History juga akan diperbarui.')) return;
    if (this.apiMode) {
      this.api.deleteSale(id).subscribe({
        next: () => {
          this.transactions.update(items => items.filter(item => item.id !== id));
          this.loadProducts();
          if (this.apiMode) this.loadSales();
          this.notifications.success('Transaksi berhasil dihapus.');
        },
        error: error => this.notifications.error(`Transaksi gagal dihapus (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.transactions.update((items) => items.filter((item) => item.id !== id));
    this.notifications.success('Transaksi berhasil dihapus.');
  }
  closeModal(): void { this.modalOpen.set(false); }
  showDetail(transaction: Transaction): void { this.detail.set(transaction); }
  closeDetail(): void { this.detail.set(null); }

  private loadProducts(): void {
    this.api.getProducts().subscribe({
      next: products => this.products.set(products),
      error: error => this.notifications.error(`Inventory could not be refreshed (HTTP ${error.status || 'network error'}).`),
    });
  }

  saveTransaction(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    const items = value.items.map(row => ({
      productId: Number(row.productId),
      quantity: Number(row.quantity),
    }));
    const selectedIds = items.map(item => item.productId);
    if (new Set(selectedIds).size !== selectedIds.length) {
      this.notifications.error('Setiap produk hanya boleh dipilih satu kali dalam satu transaksi.');
      return;
    }
    for (const item of items) {
      const product = this.products().find(candidate => candidate.id === item.productId);
      if (!product || !Number.isInteger(item.quantity) || item.quantity < 1) {
        this.notifications.error('Pilih merchandise tersedia dan masukkan jumlah bilangan bulat positif.');
        return;
      }
      if (value.status !== 'Cancelled' && item.quantity > product.stock) {
        this.notifications.error(`Stok ${product.name} tidak mencukupi. Tersedia ${product.stock}.`);
        return;
      }
    }
    if (this.apiMode) {
      const request = {
        buyer: value.buyer,
        items,
        status: value.status,
      };
      const save = this.editingId() != null
        ? this.api.updateSale(this.editingId()!, request)
        : this.api.createSale(request);
      save.subscribe({
        next: transaction => {
          this.transactions.update(items => this.editingId() != null
            ? items.map(item => item.id === transaction.id ? transaction : item)
            : [transaction, ...items]);
          this.loadProducts();
          if (this.apiMode) this.loadSales();
          this.notifications.success(this.editingId() != null ? 'Transaksi berhasil diperbarui.' : 'Transaksi berhasil ditambahkan dan tersimpan.');
          this.modalOpen.set(false);
        },
        error: error => this.notifications.error(`Transaksi gagal disimpan (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
      });
      return;
    }
    const firstProduct = this.products().find(item => item.id === items[0].productId);
    const quantity = items.reduce((sum, item) => sum + item.quantity, 0);
    const subtotal = this.previewSubtotal;
    const ppn = this.previewPpn;
    const total = this.previewTotal;
    const productName = items.length === 1
      ? firstProduct?.name ?? ''
      : `${items.length} products`;
    const demoItems = items.map((item, index) => {
      const product = this.products().find(candidate => candidate.id === item.productId);
      return {
        id: index + 1,
        productId: item.productId,
        product: product?.name ?? '',
        quantity: item.quantity,
        unitPrice: product?.price ?? 0,
        subtotal: (product?.price ?? 0) * item.quantity,
      };
    });
    const demoStatus = value.status as Transaction['status'];
    if (this.editingId() != null) {
      this.transactions.update((items) => items.map((item) => item.id === this.editingId()
        ? { ...item, buyer: value.buyer, product: productName, quantity,
            subtotal, ppn, total, status: demoStatus, items: demoItems }
        : item));
      this.notifications.success('Transaksi berhasil diperbarui.');
    } else {
      this.transactions.update((items) => [...items, {
        id: Date.now(), number: `TRX-${String(Date.now()).slice(-5)}`, buyer: value.buyer,
        product: productName, quantity, subtotal, ppn, total,
        date: new Date().toISOString().slice(0, 10), status: demoStatus, items: demoItems,
      }]);
      this.notifications.success('Transaksi berhasil ditambahkan dan tersedia di Sales History.');
    }
    this.modalOpen.set(false);
  }
}

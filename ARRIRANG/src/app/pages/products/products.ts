import { Component, OnInit, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators, ValidatorFn } from '@angular/forms';
import { inject } from '@angular/core';
import { Product } from '../../core/models/borahae.models';
import { DemoDataService } from '../../core/services/demo-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

const optionalHttpUrl: ValidatorFn = (control) => {
  const value = String(control.value ?? '').trim();
  return !value || /^https?:\/\/\S+$/i.test(value) ? null : { url: true };
};

type ProductSortKey = 'name' | 'category' | 'price' | 'stock' | 'status';
type SortDirection = 'asc' | 'desc';
type BulkPurchaseItem = { product: Product; quantity: number };

const productSortOptions: Record<string, { key: ProductSortKey; direction: SortDirection }> = {
  'name-asc': { key: 'name', direction: 'asc' },
  'name-desc': { key: 'name', direction: 'desc' },
  'category-asc': { key: 'category', direction: 'asc' },
  'category-desc': { key: 'category', direction: 'desc' },
  'price-asc': { key: 'price', direction: 'asc' },
  'price-desc': { key: 'price', direction: 'desc' },
  'stock-asc': { key: 'stock', direction: 'asc' },
  'stock-desc': { key: 'stock', direction: 'desc' },
  'status-asc': { key: 'status', direction: 'asc' },
  'status-desc': { key: 'status', direction: 'desc' },
};

@Component({
  selector: 'app-products',
  imports: [CurrencyPipe, ReactiveFormsModule],
  templateUrl: './products.html',
  styleUrl: './products.scss',
})
export class Products implements OnInit {
  readonly demo = inject(DemoDataService);
  readonly notifications = inject(NotificationService);
  readonly auth = inject(AuthService);
  private readonly api = inject(ApiDataService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly search = signal('');
  readonly category = signal('All');
  readonly status = signal('All');
  readonly products = this.apiMode ? signal<Product[]>([]) : this.demo.products;
  readonly editingId = signal<number | null>(null);
  readonly modalOpen = signal(false);
  readonly purchaseProduct = signal<Product | null>(null);
  readonly purchasePending = signal(false);
  readonly purchaseError = signal('');
  readonly bulkPurchaseOpen = signal(false);
  readonly bulkPurchasePending = signal(false);
  readonly bulkPurchaseError = signal('');
  readonly bulkPurchaseItems = signal<BulkPurchaseItem[]>([]);
  readonly maxBulkPurchaseItems = 5;
  readonly brokenImages = signal<number[]>([]);
  readonly imagePreview = signal('');
  readonly selectedIds = signal<number[]>([]);
  readonly sortKey = signal<ProductSortKey>('name');
  readonly sortDirection = signal<SortDirection>('asc');
  readonly fb = inject(FormBuilder);
  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(3)]],
    category: ['Album', Validators.required],
    description: ['', Validators.required],
    price: [0, [Validators.required, Validators.min(1)]],
    stock: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    imageUrl: ['', optionalHttpUrl],
  });
  readonly purchaseForm = this.fb.nonNullable.group({
    quantity: [1, [Validators.required, Validators.min(1), Validators.pattern(/^\d+$/)]],
  });

  get canPurchase(): boolean {
    return this.apiMode && !!this.auth.user()?.roles.includes('Viewer');
  }

  get purchaseTotal(): number {
    return (this.purchaseProduct()?.price ?? 0) * this.purchaseForm.controls.quantity.value;
  }

  get bulkPurchaseSubtotal(): number {
    const subtotal = this.bulkPurchaseItems().reduce(
      (total, item) => total + item.product.price * item.quantity,
      0,
    );
    return Math.round(subtotal * 100) / 100;
  }

  get bulkPurchasePpn(): number {
    return Math.round(this.bulkPurchaseSubtotal * 0.025 * 100) / 100;
  }

  get bulkPurchaseTotal(): number {
    return this.bulkPurchaseSubtotal + this.bulkPurchasePpn;
  }

  get isBulkPurchaseValid(): boolean {
    const items = this.bulkPurchaseItems();
    return items.length >= 2
      && items.length <= this.maxBulkPurchaseItems
      && items.every(item => this.isBulkPurchaseItemValid(item));
  }

  ngOnInit(): void {
    if (this.apiMode) this.loadProducts();
  }

  canManage(permission: string): boolean {
    return !this.apiMode || this.auth.hasPermission(permission);
  }

  loadProducts(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getProducts().subscribe({
      next: products => { this.products.set(products); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.loadError.set(`Products could not be loaded (HTTP ${error.status || 'network error'}).`);
        this.notifications.error(this.loadError());
      },
    });
  }

  get filteredProducts(): Product[] {
    const term = this.search().toLowerCase();
    const filtered = this.products().filter((product) =>
      (!term || product.name.toLowerCase().includes(term)) &&
      (this.category() === 'All' || product.category === this.category()) &&
      (this.status() === 'All' || product.status === this.status()));
    const key = this.sortKey();
    const direction = this.sortDirection() === 'asc' ? 1 : -1;
    return [...filtered].sort((a, b) => {
      const av = key === 'status' ? a.status : a[key];
      const bv = key === 'status' ? b.status : b[key];
      if (typeof av === 'number' && typeof bv === 'number') return (av - bv) * direction;
      return String(av).localeCompare(String(bv)) * direction;
    });
  }

  get sortOption(): string {
    return `${this.sortKey()}-${this.sortDirection()}`;
  }

  setSortOption(event: Event): void {
    const option = productSortOptions[(event.target as HTMLSelectElement).value];
    if (!option) {
      this.notifications.error('Pilihan pengurutan tidak valid.');
      return;
    }
    this.sortKey.set(option.key);
    this.sortDirection.set(option.direction);
  }

  setSort(key: ProductSortKey): void {
    if (this.sortKey() === key) {
      this.sortDirection.set(this.sortDirection() === 'asc' ? 'desc' : 'asc');
    } else {
      this.sortKey.set(key);
      this.sortDirection.set('asc');
    }
  }

  toggleSelection(id: number): void {
    const ids = this.selectedIds();
    if (ids.includes(id)) {
      this.selectedIds.set(ids.filter(selectedId => selectedId !== id));
      return;
    }
    if (this.canPurchase && ids.length >= this.maxBulkPurchaseItems) {
      this.notifications.error(`Pilih maksimal ${this.maxBulkPurchaseItems} produk untuk satu pesanan.`);
      return;
    }
    this.selectedIds.set([...ids, id]);
  }

  clearSelection(): void {
    if (this.bulkPurchasePending()) return;
    this.selectedIds.set([]);
  }

  togglePageSelection(): void {
    const visibleIds = this.filteredProducts.map(product => product.id);
    const allSelected = visibleIds.every(id => this.selectedIds().includes(id));
    this.selectedIds.update(ids => allSelected
      ? ids.filter(id => !visibleIds.includes(id))
      : [...new Set([...ids, ...visibleIds])]);
  }

  isPageSelected(): boolean {
    return this.filteredProducts.length > 0
      && this.filteredProducts.every(product => this.selectedIds().includes(product.id));
  }

  bulkDelete(): void {
    const ids = this.selectedIds();
    if (!this.canManage('products.delete')) {
      this.notifications.error('Anda tidak memiliki izin untuk menghapus produk.');
      return;
    }
    if (!ids.length || !window.confirm(`Hapus ${ids.length} produk terpilih?`)) return;
    if (!this.apiMode) {
      this.products.update(items => items.filter(product => !ids.includes(product.id)));
      this.selectedIds.set([]);
      this.notifications.success(`${ids.length} produk berhasil dihapus.`);
      return;
    }
    this.api.bulkDeleteProducts(ids).subscribe({
      next: result => {
        this.selectedIds.set([]);
        this.loadProducts();
        this.notifications.success(`${result.deleted} produk diproses untuk dihapus.`);
      },
      error: error => this.notifications.error(
        `Bulk delete produk gagal (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
    });
  }

  setSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
  }

  setCategory(event: Event): void {
    this.category.set((event.target as HTMLSelectElement).value);
  }

  setStatus(event: Event): void {
    this.status.set((event.target as HTMLSelectElement).value);
  }

  deleteProduct(id: number): void {
    if (!window.confirm('Hapus produk ini?')) return;
    if (this.apiMode) {
      this.api.deleteProduct(id).subscribe({
        next: () => {
          this.products.update(items => items.filter(product => product.id !== id));
          this.notifications.success('Produk berhasil dihapus.');
        },
        error: error => this.notifications.error(`Produk gagal dihapus (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.products.update((items) => items.filter((product) => product.id !== id));
    this.notifications.success('Produk berhasil dihapus.');
  }

  markImageFailed(id: number): void {
    this.brokenImages.update((ids) => ids.includes(id) ? ids : [...ids, id]);
  }

  setImagePreview(event: Event): void {
    this.imagePreview.set((event.target as HTMLInputElement).value.trim());
  }

  openCreate(): void {
    this.editingId.set(null);
    this.form.reset({ name: '', category: 'Album', description: '', price: 0, stock: 0, imageUrl: '' });
    this.imagePreview.set('');
    this.modalOpen.set(true);
  }

  openEdit(product: Product): void {
    this.editingId.set(product.id);
    this.form.reset({ name: product.name, category: product.category, description: product.description, price: product.price, stock: product.stock, imageUrl: product.imageUrl ?? '' });
    this.imagePreview.set(product.imageUrl ?? '');
    this.modalOpen.set(true);
  }

  closeModal(): void {
    this.modalOpen.set(false);
  }

  openPurchase(product: Product): void {
    if (!this.canPurchase || product.stock < 1) return;
    this.clearSelection();
    this.purchaseProduct.set(product);
    this.purchaseError.set('');
    this.purchaseForm.reset({ quantity: 1 });
  }

  openBulkPurchase(): void {
    if (!this.canPurchase || this.bulkPurchasePending()) return;
    const selectedIds = this.selectedIds();
    const selectedProducts = selectedIds
      .map(id => this.products().find(product => product.id === id))
      .filter((product): product is Product => product !== undefined && product.stock > 0);
    if (selectedProducts.length !== selectedIds.length || selectedProducts.length < 2) {
      this.notifications.error('Pilih 2 sampai 5 produk yang masih tersedia untuk dibeli sekaligus.');
      return;
    }

    this.bulkPurchaseItems.set(selectedProducts.map(product => ({ product, quantity: 1 })));
    this.bulkPurchaseError.set('');
    this.bulkPurchaseOpen.set(true);
  }

  closeBulkPurchase(): void {
    if (this.bulkPurchasePending()) return;
    this.bulkPurchaseOpen.set(false);
    this.bulkPurchaseItems.set([]);
    this.bulkPurchaseError.set('');
    this.selectedIds.set([]);
  }

  setBulkPurchaseQuantity(productId: number, event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    const parsedQuantity = Number(value);
    const quantity = Number.isFinite(parsedQuantity) ? parsedQuantity : 0;
    this.bulkPurchaseItems.update(items => items.map(item =>
      item.product.id === productId ? { ...item, quantity } : item));
    this.bulkPurchaseError.set('');
  }

  isBulkPurchaseItemValid(item: BulkPurchaseItem): boolean {
    return Number.isInteger(item.quantity) && item.quantity >= 1 && item.quantity <= item.product.stock;
  }

  placeBulkOrder(): void {
    if (!this.canPurchase || this.bulkPurchasePending()) return;
    if (!this.isBulkPurchaseValid) {
      this.bulkPurchaseError.set('Pilih 2 sampai 5 produk dan pastikan jumlah tiap produk tidak melebihi stok.');
      return;
    }

    const items = this.bulkPurchaseItems();
    const quantities = new Map(items.map(item => [item.product.id, item.quantity]));
    this.bulkPurchasePending.set(true);
    this.bulkPurchaseError.set('');
    this.api.createOrder({
      items: items.map(item => ({ productId: item.product.id, quantity: item.quantity })),
    }).subscribe({
      next: order => {
        this.products.update(products => products.map(product => {
          const quantity = quantities.get(product.id);
          if (quantity === undefined) return product;
          const stock = product.stock - quantity;
          return {
            ...product,
            stock,
            status: stock === 0 ? 'Sold out' : stock < 10 ? 'Low stock' : 'In stock',
          };
        }));
        this.bulkPurchasePending.set(false);
        this.bulkPurchaseOpen.set(false);
        this.bulkPurchaseItems.set([]);
        this.selectedIds.set([]);
        this.notifications.success(`Pesanan ${order.number} berhasil dibuat. Status: ${order.status}. Cek Sales History untuk detail.`);
      },
      error: error => {
        this.bulkPurchasePending.set(false);
        this.bulkPurchaseError.set(error.error?.message
          ?? `Pesanan gagal dibuat (HTTP ${error.status || 'network error'}). Silakan coba lagi.`);
      },
    });
  }

  closePurchase(): void {
    if (this.purchasePending()) return;
    this.purchaseProduct.set(null);
    this.purchaseError.set('');
  }

  placeOrder(): void {
    const product = this.purchaseProduct();
    if (!product || this.purchasePending()) return;
    if (this.purchaseForm.invalid) {
      this.purchaseForm.markAllAsTouched();
      return;
    }
    const quantity = this.purchaseForm.controls.quantity.value;
    if (!Number.isInteger(quantity) || quantity < 1 || quantity > product.stock) {
      this.purchaseForm.controls.quantity.setErrors({ maxStock: true });
      this.purchaseForm.controls.quantity.markAsTouched();
      return;
    }

    this.purchasePending.set(true);
    this.purchaseError.set('');
    this.api.createOrder({ productId: product.id, quantity }).subscribe({
      next: order => {
        this.products.update(items => items.map(item => {
          if (item.id !== product.id) return item;
          const stock = item.stock - quantity;
          return { ...item, stock, status: stock === 0 ? 'Sold out' : stock < 10 ? 'Low stock' : 'In stock' };
        }));
        this.purchasePending.set(false);
        this.purchaseProduct.set(null);
        this.notifications.success(`Pesanan ${order.number} berhasil dibuat. Status: ${order.status}. Cek Sales History untuk detail.`);
      },
      error: error => {
        this.purchasePending.set(false);
        this.purchaseError.set(error.error?.message
          ?? `Pesanan gagal dibuat (HTTP ${error.status || 'network error'}). Silakan coba lagi.`);
      },
    });
  }

  saveProduct(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    if (!Number.isInteger(value.stock) || value.price <= 0) {
      this.notifications.error('Harga harus lebih dari 0 dan stok harus berupa bilangan bulat non-negatif.');
      return;
    }
    const status: Product['status'] = value.stock === 0 ? 'Sold out' : value.stock < 10 ? 'Low stock' : 'In stock';
    if (this.apiMode) {
      const request = { ...value };
      const save = this.editingId() != null
        ? this.api.updateProduct(this.editingId()!, request)
        : this.api.createProduct(request);
      save.subscribe({
        next: product => {
          this.products.update(items => this.editingId() != null
            ? items.map(item => item.id === product.id ? product : item)
            : [...items, product]);
          this.notifications.success(this.editingId() != null ? 'Produk berhasil diperbarui.' : 'Produk berhasil ditambahkan.');
          this.modalOpen.set(false);
        },
        error: error => this.notifications.error(`Produk gagal disimpan (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    if (this.editingId() != null) {
      this.products.update((items) => items.map((item) => item.id === this.editingId() ? { ...item, ...value, status } : item));
      this.notifications.success('Produk berhasil diperbarui.');
    } else {
      this.products.update((items) => [...items, { id: Date.now(), ...value, status }]);
      this.notifications.success('Produk berhasil ditambahkan.');
    }
    this.modalOpen.set(false);
  }
}

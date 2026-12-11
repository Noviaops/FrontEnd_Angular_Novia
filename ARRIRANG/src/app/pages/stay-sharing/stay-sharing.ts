import { Component, OnInit, inject, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators, ValidatorFn } from '@angular/forms';
import { CurrencyPipe } from '@angular/common';
import { DemoDataService } from '../../core/services/demo-data.service';
import { StayListing } from '../../core/models/borahae.models';
import { NotificationService } from '../../core/services/notification.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

const validStayDates: ValidatorFn = (control) => {
  const checkIn = String(control.get('checkIn')?.value ?? '');
  const checkOut = String(control.get('checkOut')?.value ?? '');
  return checkIn && checkOut && checkOut < checkIn ? { checkoutBeforeCheckin: true } : null;
};

@Component({
  selector: 'app-stay-sharing',
  imports: [ReactiveFormsModule, CurrencyPipe],
  templateUrl: './stay-sharing.html',
  styleUrl: './stay-sharing.scss',
})
export class StaySharing implements OnInit {
  readonly demo = inject(DemoDataService);
  private readonly api = inject(ApiDataService);
  readonly auth = inject(AuthService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly stays = this.apiMode ? signal<StayListing[]>([]) : this.demo.stays;
  readonly notifications = inject(NotificationService);
  readonly editingId = signal<number | null>(null);
  readonly city = signal('');
  readonly availabilityFilter = signal('All');
  readonly dateFrom = signal('');
  readonly dateTo = signal('');
  readonly priceMin = signal('');
  readonly priceMax = signal('');
  readonly modalOpen = signal(false);
  readonly detail = signal<StayListing | null>(null);
  readonly fb = inject(FormBuilder);
  readonly form = this.fb.nonNullable.group({
    name: ['', Validators.required], city: ['', Validators.required], area: ['', Validators.required],
    checkIn: ['', Validators.required], checkOut: ['', Validators.required], capacity: [1, [Validators.required, Validators.min(1)]],
    price: [0, [Validators.required, Validators.min(0)]], description: ['', Validators.required], contact: ['', Validators.required],
    available: [true],
  }, { validators: validStayDates });

  ngOnInit(): void {
    if (this.apiMode) this.loadStays();
  }

  loadStays(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getStays().subscribe({
      next: stays => { this.stays.set(stays); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.loadError.set(`Stay listings could not be loaded (HTTP ${error.status || 'network error'}).`);
        this.notifications.error(this.loadError());
      },
    });
  }

  canManage(): boolean {
    return !this.apiMode || this.auth.hasPermission('stay-sharing.manage');
  }

  get filtered(): StayListing[] {
    const term = this.city().toLowerCase();
    return this.stays().filter((stay) =>
      (!term || stay.city.toLowerCase().includes(term)) &&
      (this.availabilityFilter() === 'All' ||
        (this.availabilityFilter() === 'Available' ? stay.available : !stay.available)) &&
      (!this.dateFrom() || stay.checkOut >= this.dateFrom()) &&
      (!this.dateTo() || stay.checkIn <= this.dateTo()) &&
      (!this.priceMin() || stay.price >= Number(this.priceMin())) &&
      (!this.priceMax() || stay.price <= Number(this.priceMax())));
  }

  setCity(event: Event): void { this.city.set((event.target as HTMLInputElement).value); }
  setAvailabilityFilter(event: Event): void { this.availabilityFilter.set((event.target as HTMLSelectElement).value); }
  setDateFrom(event: Event): void { this.dateFrom.set((event.target as HTMLInputElement).value); }
  setDateTo(event: Event): void { this.dateTo.set((event.target as HTMLInputElement).value); }
  setPriceMin(event: Event): void { this.priceMin.set((event.target as HTMLInputElement).value); }
  setPriceMax(event: Event): void { this.priceMax.set((event.target as HTMLInputElement).value); }
  openCreate(): void { this.editingId.set(null); this.modalOpen.set(true); this.form.reset({ name: '', city: '', area: '', checkIn: '', checkOut: '', capacity: 1, price: 0, description: '', contact: '', available: true }); }
  openEdit(stay: StayListing): void {
    this.editingId.set(stay.id);
    this.form.reset({ name: stay.name, city: stay.city, area: stay.area, checkIn: stay.checkIn, checkOut: stay.checkOut, capacity: stay.capacity, price: stay.price, description: stay.description, contact: stay.contact, available: stay.available });
    this.modalOpen.set(true);
  }
  closeModal(): void { this.modalOpen.set(false); }
  showDetail(stay: StayListing): void { this.detail.set(stay); }
  closeDetail(): void { this.detail.set(null); }
  deleteStay(id: number): void {
    if (!window.confirm('Hapus listing penginapan ini?')) return;
    if (this.apiMode) {
      this.api.deleteStay(id).subscribe({
        next: () => {
          this.stays.update(items => items.filter(item => item.id !== id));
          this.notifications.success('Stay listing berhasil dihapus.');
        },
        error: error => this.notifications.error(`Stay listing gagal dihapus (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.stays.update((items) => items.filter((item) => item.id !== id));
    this.notifications.success('Stay listing berhasil dihapus.');
  }

  saveStay(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    if (this.apiMode) {
      const save = this.editingId() != null
        ? this.api.updateStay(this.editingId()!, value)
        : this.api.createStay(value);
      save.subscribe({
        next: stay => {
          this.stays.update(items => this.editingId() != null
            ? items.map(item => item.id === stay.id ? stay : item)
            : [stay, ...items]);
          this.notifications.success(this.editingId() != null ? 'Stay listing berhasil diperbarui.' : 'Stay listing berhasil ditambahkan.');
          this.modalOpen.set(false);
        },
        error: error => this.notifications.error(`Stay listing gagal disimpan (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
      });
      return;
    }
    if (this.editingId() != null) {
      this.stays.update((items) => items.map((item) => item.id === this.editingId() ? { ...item, ...value } : item));
      this.notifications.success('Stay listing berhasil diperbarui.');
    } else {
      this.stays.update((items) => [...items, { id: Date.now(), ...value }]);
      this.notifications.success('Stay listing berhasil ditambahkan.');
    }
    this.modalOpen.set(false);
  }
}

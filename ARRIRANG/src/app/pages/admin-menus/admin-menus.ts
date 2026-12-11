import { Component, OnInit, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { inject } from '@angular/core';
import { NotificationService } from '../../core/services/notification.service';
import { MenuDataService } from '../../core/services/menu-data.service';
import { AdminMenu } from '../../core/models/borahae.models';
import { MenuService } from '../../core/services/menu.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-admin-menus',
  imports: [ReactiveFormsModule],
  templateUrl: './admin-menus.html',
  styleUrl: './admin-menus.scss',
})
export class AdminMenus implements OnInit {
  readonly notifications = inject(NotificationService);
  readonly data = inject(MenuDataService);
  readonly api = inject(MenuService);
  readonly auth = inject(AuthService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly loadError = signal('');
  readonly editingId = signal<number | null>(null);
  readonly menus = this.apiMode ? signal<AdminMenu[]>([]) : this.data.menus;
  readonly fb = inject(FormBuilder);
  readonly form = this.fb.nonNullable.group({
    label: ['', Validators.required],
    route: ['', Validators.required],
    parentId: [null as number | null],
    icon: ['bi-circle'],
    sortOrder: [0],
    permissionKey: [''],
  });

  ngOnInit(): void {
    if (this.apiMode) this.loadMenus();
  }

  loadMenus(): void {
    this.loading.set(true);
    this.loadError.set('');
    this.api.getMenus(true).subscribe({
      next: menus => { this.menus.set(menus); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.loadError.set(`Menus could not be loaded (HTTP ${error.status || 'network error'}).`);
        this.notifications.error(this.loadError());
      },
    });
  }

  canManage(): boolean {
    return !this.apiMode || this.auth.hasPermission('menus.manage');
  }

  save(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const raw = this.form.getRawValue();
    const value = { ...raw, permissionKey: raw.permissionKey || null };
    if (this.editingId() != null) {
      if (this.apiMode) {
        this.api.updateMenu(this.editingId()!, value).subscribe({
          next: updated => {
            this.menus.update(items => items.map(item => item.id === updated.id ? updated : item));
            this.notifications.success('Menu berhasil diperbarui.');
            this.resetForm();
          },
          error: error => this.notifications.error(`Menu gagal diperbarui (HTTP ${error.status || 'network error'}).`),
        });
        return;
      }
      this.menus.update((items) => items.map((item) => item.id === this.editingId() ? { id: item.id, ...value } : item));
      this.notifications.success('Menu berhasil diperbarui.');
    } else {
      if (this.apiMode) {
        this.api.createMenu(value).subscribe({
          next: created => {
            this.menus.update(items => [...items, created]);
            this.notifications.success('Menu berhasil ditambahkan.');
            this.resetForm();
          },
          error: error => this.notifications.error(`Menu gagal ditambahkan (HTTP ${error.status || 'network error'}).`),
        });
        return;
      }
      this.menus.update((items) => [...items, { id: Date.now(), ...value }]);
      this.notifications.success('Menu berhasil ditambahkan.');
    }
    this.resetForm();
  }
  edit(menu: AdminMenu): void {
    this.editingId.set(menu.id);
    this.form.reset({
      label: menu.label,
      route: menu.route,
      parentId: menu.parentId,
      icon: menu.icon,
      sortOrder: menu.sortOrder ?? 0,
      permissionKey: menu.permissionKey ?? '',
    });
  }
  delete(id: number): void {
    if (!window.confirm('Hapus menu ini?')) return;
    if (this.apiMode) {
      this.api.deleteMenu(id).subscribe({
        next: () => {
          this.loadMenus();
          this.notifications.success('Menu berhasil dihapus.');
        },
        error: error => this.notifications.error(`Menu gagal dihapus (HTTP ${error.status || 'network error'}).`),
      });
      return;
    }
    this.menus.update((items) => items.filter((item) => item.id !== id));
    this.notifications.success('Menu berhasil dihapus.');
  }

  private resetForm(): void {
    this.editingId.set(null);
    this.form.reset({ label: '', route: '', parentId: null, icon: 'bi-circle', sortOrder: 0, permissionKey: '' });
  }
}

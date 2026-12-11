import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { DemoDataService } from '../../core/services/demo-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { UserSummary } from '../../core/models/borahae.models';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-admin-users',
  imports: [ReactiveFormsModule],
  templateUrl: './admin-users.html',
  styleUrl: './admin-users.scss',
})
export class AdminUsers implements OnInit {
  readonly demo = inject(DemoDataService);
  private readonly api = inject(ApiDataService);
  readonly auth = inject(AuthService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  private readonly apiUsers = signal<UserSummary[]>([]);
  readonly users = computed(() => this.apiMode ? this.apiUsers() : this.demo.users());
  readonly availableRoles = this.apiMode ? ['Admin', 'Editor', 'Viewer'] : ['Community Admin', 'Moderator', 'ARMY Member'];
  readonly notifications = inject(NotificationService);
  readonly modalOpen = signal(false);
  readonly editingEmail = signal<string | null>(null);
  readonly editingId = signal<string | null>(null);
  readonly search = signal('');
  readonly fb = inject(FormBuilder);
  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(3)]],
    email: ['', [Validators.required, Validators.email]],
    role: [this.apiMode ? 'Viewer' : 'ARMY Member', Validators.required],
    status: ['Active', Validators.required],
    password: [''],
  });

  ngOnInit(): void {
    if (!this.apiMode) return;
    this.loading.set(true);
    this.api.getUsers().subscribe({
      next: users => { this.apiUsers.set(users); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.notifications.error(`Users could not be loaded (HTTP ${error.status || 'network error'}).`);
      },
    });
  }

  canManage(permission: string): boolean {
    return !this.apiMode || this.auth.hasPermission(permission);
  }

  get filteredUsers() {
    const term = this.search().toLowerCase();
    return this.users().filter((user) => !term || user.name.toLowerCase().includes(term) || user.email.toLowerCase().includes(term));
  }

  setSearch(event: Event): void { this.search.set((event.target as HTMLInputElement).value); }
  openCreate(): void {
    this.editingEmail.set(null);
    this.editingId.set(null);
    this.form.reset({ name: '', email: '', role: this.apiMode ? 'Viewer' : 'ARMY Member', status: 'Active', password: '' });
    this.modalOpen.set(true);
  }
  openEdit(user: { name: string; email: string; role: string; status: string }): void {
    this.editingEmail.set(user.email);
    this.editingId.set(this.apiMode ? this.apiUsers().find(item => item.email === user.email)?.id ?? null : null);
    this.form.reset({ ...user, password: '' });
    this.modalOpen.set(true);
  }
  closeModal(): void { this.modalOpen.set(false); }

  saveUser(): void {
    if (this.form.invalid) { this.form.markAllAsTouched(); return; }
    const value = this.form.getRawValue();
    if (this.apiMode) {
      if (this.editingEmail()) {
        const id = this.editingId();
        if (!id) {
          this.notifications.error('User identifier is missing; reload the user list and try again.');
          return;
        }
        this.api.updateUser(id, value).subscribe({
          next: updated => {
            this.apiUsers.update(items => items.map(item => item.id === updated.id ? updated : item));
            this.notifications.success('Pengguna berhasil diperbarui.');
            this.modalOpen.set(false);
          },
          error: error => this.notifications.error(`User update failed (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
        });
        return;
      }
      if (value.password.length < 12) {
        this.notifications.error('Password baru minimal 12 karakter.');
        return;
      }
      this.api.createUser(value).subscribe({
        next: created => {
          this.apiUsers.update(items => [...items, created]);
          this.notifications.success('Pengguna berhasil ditambahkan.');
          this.modalOpen.set(false);
        },
        error: error => this.notifications.error(`User creation failed (HTTP ${error.status || 'network error'}). ${error.error?.message ?? error.error?.errors?.join(' ') ?? ''}`),
      });
      return;
    }
    if (this.editingEmail()) {
      this.demo.users.update((items) => items.map((item) => item.email === this.editingEmail() ? {
        name: value.name, email: value.email, role: value.role, status: value.status,
      } : item));
      this.notifications.success('Pengguna berhasil diperbarui.');
    } else {
      if (this.users().some((item) => item.email === value.email)) {
        this.notifications.error('Email pengguna sudah terdaftar.');
        return;
      }
      this.demo.users.update((items) => [...items, {
        name: value.name, email: value.email, role: value.role, status: value.status,
      }]);
      this.notifications.success('Pengguna berhasil ditambahkan.');
    }
    this.modalOpen.set(false);
  }

  deleteUser(email: string): void {
    if (!window.confirm('Hapus pengguna ini?')) return;
    if (this.apiMode) {
      const user = this.apiUsers().find(item => item.email === email);
      if (!user) return;
      this.api.deleteUser(user.id).subscribe({
        next: () => {
          this.apiUsers.update(items => items.filter(item => item.id !== user.id));
          this.notifications.success('Pengguna berhasil dihapus.');
        },
        error: error => this.notifications.error(`User deactivation failed (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`),
      });
      return;
    }
    this.demo.users.update((items) => items.filter((item) => item.email !== email));
    this.notifications.success('Pengguna berhasil dihapus.');
  }
}

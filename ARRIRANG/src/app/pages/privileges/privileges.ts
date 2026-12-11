import { Component, inject, OnInit, signal } from '@angular/core';
import { DemoDataService } from '../../core/services/demo-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { ApiDataService } from '../../core/services/api-data.service';
import { AuthService } from '../../core/services/auth.service';
import { RolePermissions } from '../../core/models/borahae.models';
import { environment } from '../../../environments/environment';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-privileges',
  imports: [],
  templateUrl: './privileges.html',
  styleUrl: './privileges.scss',
})
export class Privileges implements OnInit {
  private readonly demo = inject(DemoDataService);
  private readonly api = inject(ApiDataService);
  readonly auth = inject(AuthService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly apiRoles = signal<RolePermissions[]>([]);
  readonly permissionCatalog = signal<{ key: string; description: string }[]>([]);
  readonly demoRoles = this.demo.privileges;
  readonly notifications = inject(NotificationService);

  ngOnInit(): void {
    if (!this.apiMode) return;
    this.loading.set(true);
    forkJoin({
      roles: this.api.getRoles(),
      permissions: this.api.getPermissions(),
    }).subscribe({
      next: result => {
        this.apiRoles.set(result.roles);
        this.permissionCatalog.set(result.permissions);
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.notifications.error(`Role permissions could not be loaded (HTTP ${error.status || 'network error'}).`);
      },
    });
  }

  canManage(): boolean {
    return !this.apiMode || this.auth.hasPermission('privileges.manage');
  }

  toggle(roleName: string, permission: 'dashboard' | 'products' | 'sales' | 'users' | 'menus' | 'privileges', event: Event): void {
    const checked = (event.target as HTMLInputElement).checked;
    if (this.apiMode) {
      const role = this.apiRoles().find(item => item.name === roleName);
      if (!role) return;
      const key = `${permission}.view`;
      const permissions = checked
        ? [...new Set([...role.permissions, key])]
        : role.permissions.filter(item => item !== key);
      this.api.updateRolePermissions(role.id, permissions).subscribe({
        next: () => {
          this.apiRoles.update(items => items.map(item => item.id === role.id ? { ...item, permissions, [permission]: checked } : item));
          this.notifications.success(`Hak akses ${roleName} berhasil diperbarui.`);
        },
        error: error => {
          (event.target as HTMLInputElement).checked = !checked;
          this.notifications.error(`Hak akses gagal diperbarui (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`);
        },
      });
      return;
    }
    this.demo.privileges.update((items) => items.map((role) => role.name === roleName ? { ...role, [permission]: checked } : role));
    this.notifications.success(`Hak akses ${roleName} berhasil diperbarui.`);
  }

  togglePermission(role: RolePermissions, permissionKey: string, event: Event): void {
    if (role.name === 'Admin') {
      (event.target as HTMLInputElement).checked = true;
      return;
    }
    const checked = (event.target as HTMLInputElement).checked;
    const permissions = checked
      ? [...new Set([...role.permissions, permissionKey])]
      : role.permissions.filter(permission => permission !== permissionKey);
    this.api.updateRolePermissions(role.id, permissions).subscribe({
      next: () => {
        this.apiRoles.update(items => items.map(item => item.id === role.id
          ? {
              ...item,
              permissions,
              dashboard: permissions.includes('dashboard.view'),
              products: permissions.includes('products.view'),
              sales: permissions.includes('sales.view'),
              users: permissions.includes('users.view'),
              menus: permissions.includes('menus.view'),
              privileges: permissions.includes('privileges.view'),
            }
          : item));
        this.notifications.success(`Permission ${permissionKey} on ${role.name} updated.`);
      },
      error: error => {
        (event.target as HTMLInputElement).checked = !checked;
        this.notifications.error(`Permission update failed (HTTP ${error.status || 'network error'}). ${error.error?.message ?? ''}`);
      },
    });
  }
}

import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { AdminMenu } from '../models/borahae.models';
import { MenuNode } from '../models/menu-node';
import { StorageStatusService } from './storage-status.service';

const DEFAULT_MENUS: AdminMenu[] = [
  { id: 1, label: 'Dashboard', route: '/dashboard', parentId: null, icon: 'bi-grid-1x2' },
  { id: 2, label: 'Todos', route: '/todos', parentId: null, icon: 'bi-check2-square' },
  { id: 3, label: 'Products', route: '/products', parentId: null, icon: 'bi-box-seam' },
  { id: 4, label: 'Sales', route: '/sales', parentId: null, icon: 'bi-cart3' },
  { id: 41, label: 'Sales History', route: '/sales/history', parentId: 4, icon: 'bi-clock-history' },
  { id: 5, label: 'Admin', route: '/admin/users', parentId: null, icon: 'bi-gear' },
  { id: 51, label: 'Users', route: '/admin/users', parentId: 5, icon: 'bi-people' },
  { id: 52, label: 'Menus', route: '/admin/menus', parentId: 5, icon: 'bi-list-nested' },
  { id: 53, label: 'Privileges', route: '/admin/privileges', parentId: 5, icon: 'bi-shield-lock' },
  { id: 6, label: 'BTS Members', route: '/members', parentId: null, icon: 'bi-people-fill' },
  { id: 7, label: 'ARIRANG Album', route: '/album', parentId: null, icon: 'bi-music-note-list' },
  { id: 8, label: 'ARMY Stay Sharing', route: '/stay-sharing', parentId: null, icon: 'bi-house-heart' },
  { id: 9, label: 'Custom Menu', route: '/custom/9001', parentId: null, icon: 'bi-stars' },
];

@Injectable({ providedIn: 'root' })
export class MenuDataService {
  private readonly storageStatus = inject(StorageStatusService);
  readonly menus = signal<AdminMenu[]>(this.loadMenus());
  readonly menuTree = computed<MenuNode[]>(() => {
    const nodes = new Map<number, MenuNode>();
    for (const menu of this.menus()) {
      nodes.set(menu.id, { id: menu.id, label: menu.label, route: menu.route, icon: menu.icon, children: [] });
    }

    const roots: MenuNode[] = [];
    for (const menu of this.menus()) {
      const node = nodes.get(menu.id)!;
      const parent = menu.parentId === null ? undefined : nodes.get(menu.parentId);
      if (parent) {
        parent.children!.push(node);
      } else {
        roots.push(node);
      }
    }
    return roots;
  });

  constructor() {
    effect(() => this.save(this.menus()));
  }

  private loadMenus(): AdminMenu[] {
    try {
      const value = localStorage.getItem('borahae.menus');
      if (!value) return DEFAULT_MENUS;
      const parsed: unknown = JSON.parse(value);
      if (!Array.isArray(parsed)) throw new Error('Stored menu data is not an array.');
      const stored = parsed as AdminMenu[];
      const previousIds = new Set([1, 2, 3, 4, 41]);
      if (stored.length === previousIds.size && stored.every((menu) => previousIds.has(menu.id))) {
        const storedIds = new Set(stored.map((menu) => menu.id));
        return [...stored, ...DEFAULT_MENUS.filter((menu) => !storedIds.has(menu.id))];
      }
      return stored;
    } catch (error) {
      this.storageStatus.setError('borahae.menus', `Local demo menus could not be loaded: ${this.errorMessage(error)}`);
      return DEFAULT_MENUS;
    }
  }

  private save(menus: AdminMenu[]): void {
    try {
      localStorage.setItem('borahae.menus', JSON.stringify(menus));
      this.storageStatus.setError('borahae.menus', null);
    } catch (error) {
      this.storageStatus.setError('borahae.menus', `Local demo menus could not be saved: ${this.errorMessage(error)}`);
    }
  }

  private errorMessage(error: unknown): string {
    return error instanceof Error ? error.message : 'Browser storage is unavailable.';
  }
}

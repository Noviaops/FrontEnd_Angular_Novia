import { Component, DestroyRef, OnInit, computed, effect, inject, output, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { Subscription, filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MenuNode } from '../../core/models/menu-node';
import { MenuDataService } from '../../core/services/menu-data.service';
import { MenuService } from '../../core/services/menu.service';
import { NotificationService } from '../../core/services/notification.service';
import { AuthService } from '../../core/services/auth.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss',
})
export class Sidebar implements OnInit {
  readonly navigate = output<void>();
  readonly expanded = signal<Record<string, boolean>>({});
  private readonly apiMenus = signal<MenuNode[]>([]);
  readonly menus = computed(() => environment.menuSource === 'demo' ? this.menuData.menuTree() : this.apiMenus());
  readonly loading = signal(environment.menuSource === 'api');
  readonly error = signal('');
  readonly menuService = inject(MenuService);
  private readonly menuData = inject(MenuDataService);
  private readonly notifications = inject(NotificationService);
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private menuLoadStarted = false;
  private lastMenuToken: string | null = null;
  private menuRequest?: Subscription;
  private readonly authMenuEffect = effect(() => {
    if (environment.menuSource !== 'api') return;
    const token = this.auth.accessToken();
    if (!token) {
      this.menuRequest?.unsubscribe();
      this.menuRequest = undefined;
      this.apiMenus.set([]);
      this.menuLoadStarted = false;
      this.lastMenuToken = null;
      this.loading.set(false);
      this.error.set('Sign in to load menus from the API.');
      return;
    }
    if (!this.menuLoadStarted || token !== this.lastMenuToken) this.loadMenus();
  });

  ngOnInit(): void {
    if (environment.menuSource === 'demo') {
      this.expandActiveParent();
    }
    this.router.events.pipe(
      filter((event): event is NavigationEnd => event instanceof NavigationEnd),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe(() => {
      this.expandActiveParent();
    });
    if (environment.menuSource === 'api') {
      this.menuService.menusChanged.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
        if (this.auth.accessToken()) this.loadMenus();
      });
    }
  }

  retry(): void {
    if (environment.menuSource === 'api') this.loadMenus();
  }

  private loadMenus(): void {
    this.menuRequest?.unsubscribe();
    this.loading.set(true);
    this.error.set('');
    this.menuLoadStarted = true;
    this.lastMenuToken = this.auth.accessToken();
    this.menuRequest = this.menuService.getMenus().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (menus) => {
        this.apiMenus.set(menus);
        this.loading.set(false);
        this.expandActiveParent();
      },
      error: (error) => {
        this.loading.set(false);
        const message = this.errorMessage(error);
        this.error.set(message);
        this.notifications.error(message);
      },
    });
  }

  private errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) {
        return `Tidak dapat mengakses ${environment.menuApiUrl}. Periksa backend, URL API, dan konfigurasi CORS.`;
      }
      if (error.status === 200) {
        return `${environment.menuApiUrl} mengembalikan respons non-JSON atau JSON yang tidak valid. Pastikan URL API tidak terkena SPA fallback dan backend mengirim application/json.`;
      }
      return `GET ${environment.menuApiUrl} gagal (HTTP ${error.status}). ${error.message}`;
    }
    return `Respons menu dari ${environment.menuApiUrl} tidak valid. ${error instanceof Error ? error.message : 'Periksa kontrak API.'}`;
  }

  private expandActiveParent(): void {
    const activeRoute = this.router.url.split('?')[0];
    this.expanded.update((current) => {
      const next = { ...current };
      for (const menu of this.menus()) {
        const children = this.menuService.children(menu);
        if (children.some((child) => this.menuService.route(child) === activeRoute)) {
          next[String(menu.id)] = true;
        }
      }
      return next;
    });
  }

  toggleParent(menu: MenuNode): void {
    if (!this.menuService.children(menu).length) return;
    this.expanded.update((value) => ({ ...value, [String(menu.id)]: !value[String(menu.id)] }));
  }

  hasExplicitRoute(menu: MenuNode): boolean {
    return !!(menu.route || menu.path || menu.url || menu.menuId != null);
  }

  isMenuActive(menu: MenuNode): boolean {
    if (!this.hasExplicitRoute(menu)) return false;
    const route = this.menuService.route(menu);
    return this.router.isActive(this.router.createUrlTree([route]), {
      paths: 'exact',
      queryParams: 'ignored',
      matrixParams: 'ignored',
      fragment: 'ignored',
    });
  }
}

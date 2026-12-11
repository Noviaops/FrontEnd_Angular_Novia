import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { HttpResponse } from '@angular/common/http';
import { Observable, Subject, map, tap } from 'rxjs';
import { MenuNode } from '../models/menu-node';
import { environment } from '../../../environments/environment';
import { AdminMenu } from '../models/borahae.models';

@Injectable({ providedIn: 'root' })
export class MenuService {
  private readonly http = inject(HttpClient);
  private readonly changes = new Subject<void>();
  readonly menusChanged = this.changes.asObservable();

  getMenus(): Observable<MenuNode[]>;
  getMenus(flat: true): Observable<AdminMenu[]>;
  getMenus(flat: false): Observable<MenuNode[]>;
  getMenus(flat = false): Observable<MenuNode[] | AdminMenu[]> {
    const url = flat ? `${environment.menuApiUrl}?flat=true` : environment.menuApiUrl;
    return this.http.get<unknown>(url, { observe: 'response' }).pipe(
      map(response => {
        const menus = this.parseResponse(response);
        return flat ? menus.map(menu => this.toAdminMenu(menu)) : menus;
      }),
    );
  }

  createMenu(menu: Omit<AdminMenu, 'id'>): Observable<AdminMenu> {
    return this.http.post<AdminMenu>(environment.menuApiUrl, { ...menu, isActive: true, sortOrder: menu.sortOrder ?? 0 })
      .pipe(tap(() => this.changes.next()));
  }

  updateMenu(id: number, menu: Omit<AdminMenu, 'id'>): Observable<AdminMenu> {
    return this.http.put<AdminMenu>(`${environment.menuApiUrl}/${id}`, { ...menu, isActive: true, sortOrder: menu.sortOrder ?? 0 })
      .pipe(tap(() => this.changes.next()));
  }

  deleteMenu(id: number): Observable<void> {
    return this.http.delete<void>(`${environment.menuApiUrl}/${id}`).pipe(tap(() => this.changes.next()));
  }

  private parseResponse(response: HttpResponse<unknown>): MenuNode[] {
    const contentType = response.headers.get('content-type');
    if (contentType && !/\bjson\b/i.test(contentType)) {
      throw new Error(`Expected a JSON response but received "${contentType}".`);
    }

    const body = response.body;
    const menus = Array.isArray(body)
      ? body
      : this.isRecord(body) && Array.isArray(body['data'])
        ? body['data']
        : null;
    if (!menus) {
      throw new Error('Expected a menu array or an object containing a data array.');
    }
    if (!menus.every((menu) => this.isMenuNode(menu))) {
      throw new Error('The response contains a menu that does not match the MenuNode structure.');
    }
    return menus;
  }

  private isMenuNode(value: unknown): value is MenuNode {
    if (!this.isRecord(value)) return false;
    const id = value['id'];
    if (!(typeof id === 'number' || (typeof id === 'string' && id.length > 0))) return false;
    if (!['label', 'name', 'title'].some((key) => typeof value[key] === 'string')) return false;
    for (const key of ['icon', 'iconClass', 'route', 'url', 'path']) {
      if (value[key] !== undefined && typeof value[key] !== 'string') return false;
    }
    for (const key of ['children', 'subMenus', 'childMenus']) {
      if (value[key] !== undefined && (!Array.isArray(value[key]) || !value[key].every((child) => this.isMenuNode(child)))) {
        return false;
      }
    }
    return true;
  }

  private isRecord(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null && !Array.isArray(value);
  }

  private toAdminMenu(menu: MenuNode): AdminMenu {
    const id = Number(menu.id);
    if (!Number.isSafeInteger(id) || id < 1 || typeof menu.route !== 'string') {
      throw new Error('Flat menu response must include a numeric id and route.');
    }
    return {
      id,
      label: this.label(menu),
      route: this.route(menu),
      parentId: menu.parentId ?? null,
      icon: this.icon(menu),
      sortOrder: menu.sortOrder ?? 0,
      permissionKey: menu.permissionKey ?? null,
    };
  }

  label(menu: MenuNode): string {
    return menu.label ?? menu.name ?? menu.title ?? 'Unnamed menu';
  }

  icon(menu: MenuNode): string {
    return menu.icon ?? menu.iconClass ?? 'bi-circle';
  }

  route(menu: MenuNode): string {
    if (menu.route) return menu.route;
    if (menu.path) return menu.path.startsWith('/') ? menu.path : `/${menu.path}`;
    if (menu.url) return menu.url;
    if (menu.menuId != null) return `/custom/${menu.menuId}`;
    return `/custom/${menu.id}`;
  }

  children(menu: MenuNode): MenuNode[] {
    return menu.children ?? menu.subMenus ?? menu.childMenus ?? [];
  }
}

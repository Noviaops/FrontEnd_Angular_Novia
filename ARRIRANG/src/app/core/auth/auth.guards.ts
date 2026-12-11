import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from '../services/auth.service';
import { environment } from '../../../environments/environment';
import { MenuService } from '../services/menu.service';
import { NotificationService } from '../services/notification.service';
import { catchError, map, of } from 'rxjs';
import { MenuNode } from '../models/menu-node';

export const authGuard: CanActivateFn = (_route, state) => {
  if (environment.dataSource === 'demo') return true;
  const auth = inject(AuthService);
  if (auth.accessToken()) return true;
  return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

export const permissionGuard: CanActivateFn = route => {
  if (environment.dataSource === 'demo') return true;
  const required = route.data['permission'] as string | undefined;
  return !required || inject(AuthService).hasPermission(required)
    ? true
    : inject(Router).createUrlTree(['/forbidden']);
};

export const customMenuGuard: CanActivateFn = route => {
  if (environment.dataSource === 'demo') return true;
  const auth = inject(AuthService);
  const menus = inject(MenuService);
  const notifications = inject(NotificationService);
  const router = inject(Router);
  const menuId = route.paramMap.get('menuId');
  if (!menuId) return router.createUrlTree(['/forbidden']);

  return menus.getMenus().pipe(
    map(items => {
      const menu = findMenu(items, menuId);
      return menu && (!menu.permissionKey || auth.hasPermission(menu.permissionKey))
        ? true
        : router.createUrlTree(['/forbidden']);
    }),
    catchError((error: unknown) => {
      notifications.error(`Custom menu authorization could not be verified. ${error instanceof Error ? error.message : 'Check the API connection.'}`);
      return of(router.createUrlTree(['/forbidden']));
    }),
  );
};

function findMenu(items: MenuNode[], id: string): MenuNode | undefined {
  for (const item of items) {
    if (String(item.id) === id || String(item.menuId) === id) return item;
    const child = findMenu(item.children ?? item.subMenus ?? item.childMenus ?? [], id);
    if (child) return child;
  }
  return undefined;
}

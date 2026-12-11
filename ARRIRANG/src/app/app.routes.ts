import { Routes } from '@angular/router';
import { authGuard, customMenuGuard, permissionGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  { path: 'login', loadComponent: () => import('./pages/login/login').then((m) => m.Login) },
  { path: 'forbidden', loadComponent: () => import('./pages/forbidden/forbidden').then((m) => m.Forbidden) },
  {
    path: 'dashboard',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'dashboard.view' },
    loadComponent: () => import('./pages/dashboard/dashboard').then((m) => m.Dashboard),
  },
  {
    path: 'todos',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'todos.view' },
    loadComponent: () => import('./pages/todos/todos').then((m) => m.Todos),
  },
  {
    path: 'products',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'products.view' },
    loadComponent: () => import('./pages/products/products').then((m) => m.Products),
  },
  {
    path: 'sales',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'sales.view' },
    loadComponent: () => import('./pages/sales/sales').then((m) => m.Sales),
  },
  {
    path: 'sales/history',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'sales.view' },
    loadComponent: () => import('./pages/sales-history/sales-history').then((m) => m.SalesHistory),
  },
  {
    path: 'admin/users',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'users.view' },
    loadComponent: () => import('./pages/admin-users/admin-users').then((m) => m.AdminUsers),
  },
  {
    path: 'admin/menus',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'menus.view' },
    loadComponent: () => import('./pages/admin-menus/admin-menus').then((m) => m.AdminMenus),
  },
  {
    path: 'admin/privileges',
    canActivate: [authGuard, permissionGuard],
    data: { permission: 'privileges.view' },
    loadComponent: () => import('./pages/privileges/privileges').then((m) => m.Privileges),
  },
  { path: 'members', canActivate: [authGuard, permissionGuard], data: { permission: 'members.view' }, loadComponent: () => import('./pages/bts-members/bts-members').then((m) => m.BtsMembers) },
  { path: 'album', canActivate: [authGuard, permissionGuard], data: { permission: 'albums.view' }, loadComponent: () => import('./pages/arirang-album/arirang-album').then((m) => m.ArirangAlbum) },
  { path: 'stay-sharing', canActivate: [authGuard, permissionGuard], data: { permission: 'stay-sharing.view' }, loadComponent: () => import('./pages/stay-sharing/stay-sharing').then((m) => m.StaySharing) },
  {
    path: 'custom/:menuId',
    canActivate: [authGuard, customMenuGuard],
    loadComponent: () => import('./pages/custom/custom').then((m) => m.Custom),
  },
  { path: '**', redirectTo: 'dashboard' },
];

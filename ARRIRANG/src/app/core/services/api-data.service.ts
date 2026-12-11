import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import {
  Album, ArmyTodo, BtsMember, DashboardProduct, DashboardSummary, MonthlySales, Product,
  RolePermissions, StayListing, Transaction, UserSummary,
} from '../models/borahae.models';
import { environment } from '../../../environments/environment';

interface ApiSale extends Transaction {
  date: string;
  productId: number;
}

interface ApiRole {
  id: string;
  name: string;
  permissions: string[];
}

export interface PagedSales {
  items: Transaction[];
  total: number;
  page: number;
  perPage: number;
  lastPage: number;
}

@Injectable({ providedIn: 'root' })
export class ApiDataService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  getProducts(filters: { search?: string; category?: string } = {}): Observable<Product[]> {
    let params = new HttpParams();
    if (filters.search) params = params.set('search', filters.search);
    if (filters.category && filters.category !== 'All') params = params.set('category', filters.category);
    return this.http.get<Product[]>(`${this.base}/products`, { params });
  }
  createProduct(product: Omit<Product, 'id' | 'status'>): Observable<Product> {
    return this.http.post<Product>(`${this.base}/products`, product);
  }
  updateProduct(id: number, product: Omit<Product, 'id' | 'status'>): Observable<Product> {
    return this.http.put<Product>(`${this.base}/products/${id}`, product);
  }
  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/products/${id}`);
  }
  bulkDeleteProducts(ids: number[]): Observable<{ deleted: number }> {
    return this.http.post<{ deleted: number }>(`${this.base}/products/bulk-delete`, { ids });
  }

  getTodos(): Observable<ArmyTodo[]> {
    return this.http.get<ArmyTodo[]>(`${this.base}/todos`);
  }
  createTodo(todo: Omit<ArmyTodo, 'id'>): Observable<ArmyTodo> {
    return this.http.post<ArmyTodo>(`${this.base}/todos`, { ...todo, isCompleted: todo.done });
  }
  updateTodo(id: number, todo: Omit<ArmyTodo, 'id'>): Observable<ArmyTodo> {
    return this.http.put<ArmyTodo>(`${this.base}/todos/${id}`, { ...todo, isCompleted: todo.done });
  }
  deleteTodo(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/todos/${id}`);
  }

  getSales(filters: { search?: string; status?: string; from?: string; to?: string } = {}): Observable<Transaction[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value && value !== 'All') params = params.set(key, value);
    }
    return this.http.get<ApiSale[]>(`${this.base}/sales`, { params }).pipe(map(items => items.map(item => ({
      ...item,
      date: item.date.slice(0, 10),
    }))));
  }
  getPagedSales(filters: {
    search?: string;
    status?: string;
    from?: string;
    to?: string;
    page?: number;
    perPage?: number;
    sort?: string;
    sortDirection?: 'asc' | 'desc';
  }): Observable<PagedSales> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== null && value !== '' && value !== 'All') {
        params = params.set(key, String(value));
      }
    }
    return this.http.get<{items: ApiSale[]; total: number; page: number; perPage: number; lastPage: number}>(
      `${this.base}/sales`,
      { params },
    ).pipe(map(result => ({
      ...result,
      items: result.items.map(item => ({ ...item, date: item.date.slice(0, 10) })),
    })));
  }
  createSale(sale: {
    buyer: string;
    productId?: number;
    quantity?: number;
    items?: { productId: number; quantity: number }[];
    status: string;
  }): Observable<Transaction> {
    const items = sale.items?.length
      ? sale.items
      : [{ productId: sale.productId!, quantity: sale.quantity! }];
    return this.http.post<ApiSale>(`${this.base}/sales`, {
      buyer: sale.buyer,
      items,
      status: sale.status,
      notes: null,
    }).pipe(map(item => ({
      ...item, date: item.date.slice(0, 10),
    })));
  }
  createOrder(order:
    | { productId: number; quantity: number }
    | { items: { productId: number; quantity: number }[] }): Observable<Transaction> {
    return this.http.post<ApiSale>(`${this.base}/orders`, order).pipe(map(item => ({
      ...item, date: item.date.slice(0, 10),
    })));
  }
  updateSale(id: number, sale: {
    buyer: string;
    productId?: number;
    quantity?: number;
    items?: { productId: number; quantity: number }[];
    status: string;
  }): Observable<Transaction> {
    const items = sale.items?.length
      ? sale.items
      : [{ productId: sale.productId!, quantity: sale.quantity! }];
    return this.http.put<ApiSale>(`${this.base}/sales/${id}`, {
      buyer: sale.buyer,
      items,
      status: sale.status,
      notes: null,
    }).pipe(map(item => ({
      ...item, date: item.date.slice(0, 10),
    })));
  }
  deleteSale(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/sales/${id}`);
  }
  bulkDeleteSales(ids: number[]): Observable<{ deleted: number }> {
    return this.http.post<{ deleted: number }>(`${this.base}/sales/bulk-delete`, { ids });
  }

  getUsers(): Observable<UserSummary[]> {
    return this.http.get<UserSummary[]>(`${this.base}/users`);
  }
  createUser(user: { name: string; email: string; role: string; status: string; password: string }): Observable<UserSummary> {
    return this.http.post<UserSummary>(`${this.base}/users`, {
      fullName: user.name, email: user.email, role: user.role, isActive: user.status === 'Active', password: user.password,
    });
  }
  updateUser(id: string, user: { name: string; email: string; role: string; status: string }): Observable<UserSummary> {
    return this.http.put<UserSummary>(`${this.base}/users/${id}`, {
      fullName: user.name, email: user.email, role: user.role, isActive: user.status === 'Active',
    });
  }
  deleteUser(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/users/${id}`);
  }

  getRoles(): Observable<RolePermissions[]> {
    return this.http.get<ApiRole[]>(`${this.base}/roles`).pipe(map(roles => roles.map(role => ({
      ...role,
      dashboard: role.permissions.includes('dashboard.view'),
      products: role.permissions.includes('products.view'),
      sales: role.permissions.includes('sales.view'),
      users: role.permissions.includes('users.view'),
      menus: role.permissions.includes('menus.view'),
      privileges: role.permissions.includes('privileges.view'),
    }))));
  }
  updateRolePermissions(id: string, permissions: string[]): Observable<void> {
    return this.http.put<void>(`${this.base}/roles/${id}/permissions`, { permissionKeys: permissions });
  }
  getPermissions(): Observable<{ key: string; description: string }[]> {
    return this.http.get<{ key: string; description: string }[]>(`${this.base}/permissions`);
  }

  getStays(filters: { city?: string; from?: string; to?: string; status?: string } = {}): Observable<StayListing[]> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value && value !== 'All') params = params.set(key, value);
    }
    return this.http.get<StayListing[]>(`${this.base}/stay-sharings`, { params });
  }
  createStay(stay: Omit<StayListing, 'id'>): Observable<StayListing> {
    return this.http.post<StayListing>(`${this.base}/stay-sharings`, this.toStayRequest(stay));
  }
  updateStay(id: number, stay: Omit<StayListing, 'id'>): Observable<StayListing> {
    return this.http.put<StayListing>(`${this.base}/stay-sharings/${id}`, this.toStayRequest(stay));
  }
  deleteStay(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/stay-sharings/${id}`);
  }

  getMembers(): Observable<BtsMember[]> {
    return this.http.get<BtsMember[]>(`${this.base}/members`);
  }
  getAlbums(): Observable<Album[]> {
    return this.http.get<Album[]>(`${this.base}/albums`);
  }
  getDashboardSummary(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.base}/dashboard/summary`);
  }
  getSalesSummary(months = 6): Observable<MonthlySales[]> {
    return this.http.get<MonthlySales[]>(`${this.base}/dashboard/sales-summary`, { params: { months } });
  }
  getRecentTransactions(): Observable<Transaction[]> {
    return this.http.get<ApiSale[]>(`${this.base}/dashboard/recent-transactions`).pipe(map(items => items.map(item => ({
      ...item, date: item.date.slice(0, 10),
    }))));
  }
  getPopularProducts(): Observable<DashboardProduct[]> {
    return this.http.get<DashboardProduct[]>(`${this.base}/dashboard/popular-products`);
  }

  private toStayRequest(stay: Omit<StayListing, 'id'>): Record<string, unknown> {
    return {
      name: stay.name,
      city: stay.city,
      area: stay.area,
      checkIn: stay.checkIn,
      checkOut: stay.checkOut,
      capacity: stay.capacity,
      price: stay.price,
      description: stay.description,
      contact: stay.contact,
      available: stay.available,
    };
  }
}

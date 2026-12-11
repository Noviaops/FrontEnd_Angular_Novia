import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, finalize, firstValueFrom, shareReplay, tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: AuthUser;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  readonly accessToken = signal<string | null>(null);
  readonly user = signal<AuthUser | null>(null);
  readonly initializationError = signal('');
  private refreshRequest?: Observable<AuthResponse | null>;

  async initialize(): Promise<void> {
    if (environment.dataSource !== 'api') return;
    try {
      await firstValueFrom(this.refresh());
    } catch (error) {
      this.clearSession();
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        this.initializationError.set(this.describeAuthError(error));
      }
    }
  }

  describeAuthError(error: unknown): string {
    if (!(error instanceof HttpErrorResponse)) {
      return 'Terjadi kesalahan saat menghubungi layanan autentikasi.';
    }
    if (error.status === 0) {
      return 'Backend tidak dapat dihubungi. Pastikan API berjalan dan proxy /api mengarah ke http://localhost:5080.';
    }
    if (error.status === 401) {
      return 'Email atau password salah, atau akun tidak aktif.';
    }
    if (error.status === 403) {
      return 'Permintaan ditolak (HTTP 403). Periksa autentikasi dan izin akses.';
    }
    if (error.status === 404) {
      return 'Endpoint autentikasi tidak ditemukan (HTTP 404). Periksa base URL API dan konfigurasi proxy /api.';
    }
    if (error.status >= 200 && error.status < 300 && error.error instanceof SyntaxError) {
      return 'Endpoint autentikasi mengembalikan respons non-JSON. Periksa proxy /api dan pastikan permintaan diteruskan ke backend, bukan fallback Angular.';
    }
    return `Backend mengembalikan HTTP ${error.status}. Periksa status API dan log backend.`;
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${environment.apiBaseUrl}/auth/login`, { email, password }, { withCredentials: true })
      .pipe(tap(response => this.setSession(response)));
  }

  refresh(): Observable<AuthResponse | null> {
    if (!this.refreshRequest) {
      this.refreshRequest = this.http.post<AuthResponse | null>(
        `${environment.apiBaseUrl}/auth/refresh`,
        {},
        { withCredentials: true },
      ).pipe(
        tap(response => { if (response) this.setSession(response); }),
        shareReplay(1),
        finalize(() => { this.refreshRequest = undefined; }),
      );
    }
    return this.refreshRequest;
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${environment.apiBaseUrl}/auth/logout`, {}, { withCredentials: true })
      .pipe(finalize(() => this.clearSession()));
  }

  clearSession(): void {
    this.accessToken.set(null);
    this.user.set(null);
  }

  hasPermission(permission: string): boolean {
    const user = this.user();
    return !!user && (user.roles.includes('Admin') || user.permissions.includes(permission));
  }

  private setSession(response: AuthResponse): void {
    this.accessToken.set(response.accessToken);
    this.user.set(response.user);
    this.initializationError.set('');
  }
}

import { provideHttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

describe('AuthService permissions', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient()],
    });
  });

  it('grants every permission to Admin even when no permission claims are present', () => {
    const auth = TestBed.inject(AuthService);
    auth.user.set({
      id: 'admin',
      email: 'admin@example.com',
      fullName: 'Admin',
      roles: ['Admin'],
      permissions: [],
    });

    expect(auth.hasPermission('privileges.manage')).toBe(true);
    expect(auth.hasPermission('users.delete')).toBe(true);
  });

  it('grants only explicit permissions to non-Admin roles', () => {
    const auth = TestBed.inject(AuthService);
    auth.user.set({
      id: 'viewer',
      email: 'viewer@example.com',
      fullName: 'Viewer',
      roles: ['Viewer'],
      permissions: ['products.view'],
    });

    expect(auth.hasPermission('products.view')).toBe(true);
    expect(auth.hasPermission('products.delete')).toBe(false);
  });

  it('denies permissions when no user is authenticated', () => {
    expect(TestBed.inject(AuthService).hasPermission('dashboard.view')).toBe(false);
  });
});

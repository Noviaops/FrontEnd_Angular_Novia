import { Component, computed, inject, output } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { NotificationService } from '../../core/services/notification.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-header',
  imports: [RouterLink],
  templateUrl: './header.html',
  styleUrl: './header.scss',
})
export class Header {
  readonly toggleSidebar = output<void>();
  readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);
  readonly apiMode = environment.dataSource === 'api';
  readonly displayName = computed(() => this.auth.user()?.fullName ?? this.auth.user()?.email ?? 'Account');
  readonly initials = computed(() => this.displayName().split(/\s+/).slice(0, 2).map(part => part[0]).join('').toUpperCase());

  logout(): void {
    this.auth.logout().subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: () => {
        this.notifications.error('Logout API gagal. Sesi lokal telah dihapus.');
        void this.router.navigateByUrl('/login');
      },
    });
  }
}

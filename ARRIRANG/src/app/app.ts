import { Component, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { Header } from './layout/header/header';
import { Sidebar } from './layout/sidebar/sidebar';
import { NotificationService } from './core/services/notification.service';
import { StorageStatusService } from './core/services/storage-status.service';
import { inject } from '@angular/core';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, Header, Sidebar],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  readonly notifications = inject(NotificationService);
  readonly storageStatus = inject(StorageStatusService);
  protected readonly sidebarCollapsed = signal(false);
  protected readonly sidebarOpen = signal(false);

  toggleSidebar(): void {
    if (window.innerWidth < 992) {
      this.sidebarOpen.update((value) => !value);
      return;
    }
    this.sidebarCollapsed.update((value) => !value);
  }

  closeSidebar(): void {
    this.sidebarOpen.set(false);
  }
}

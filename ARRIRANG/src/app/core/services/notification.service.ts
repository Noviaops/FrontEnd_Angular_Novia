import { Injectable, signal } from '@angular/core';

export interface Notice {
  id: number;
  type: 'success' | 'danger';
  message: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  readonly notices = signal<Notice[]>([]);

  success(message: string): void {
    this.add('success', message);
  }

  error(message: string): void {
    this.add('danger', message);
  }

  private add(type: Notice['type'], message: string): void {
    const notice: Notice = { id: Date.now(), type, message };
    this.notices.update((items) => [...items, notice]);
    window.setTimeout(() => {
      this.notices.update((items) => items.filter((item) => item.id !== notice.id));
    }, 4000);
  }

  dismiss(id: number): void {
    this.notices.update((items) => items.filter((item) => item.id !== id));
  }
}

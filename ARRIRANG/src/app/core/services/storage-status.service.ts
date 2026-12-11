import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class StorageStatusService {
  readonly errors = signal<string[]>([]);

  setError(key: string, message: string | null): void {
    this.errors.update((errors) => {
      const current = errors.filter((error) => !error.startsWith(`[${key}]`));
      return message ? [...current, `[${key}] ${message}`] : current;
    });
  }
}

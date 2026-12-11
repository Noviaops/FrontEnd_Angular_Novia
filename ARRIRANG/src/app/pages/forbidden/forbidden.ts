import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-forbidden',
  imports: [RouterLink],
  template: `
    <section class="empty-state access-denied">
      <i class="bi bi-shield-lock"></i>
      <h1>Access unavailable</h1>
      <p>Your account does not have permission to view this page.</p>
      <a class="btn btn-purple" routerLink="/dashboard">Return to dashboard</a>
    </section>
  `,
  styles: [`.access-denied { min-height: 55vh; }`],
})
export class Forbidden {}

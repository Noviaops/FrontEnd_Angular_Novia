import { Component } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

@Component({
  selector: 'app-custom',
  imports: [],
  templateUrl: './custom.html',
  styleUrl: './custom.scss',
})
export class Custom {
  menuId = 'dynamic';
  constructor(route: ActivatedRoute) {
    this.menuId = route.snapshot.paramMap.get('menuId') ?? route.snapshot.routeConfig?.path?.split('/').pop() ?? 'dynamic';
  }
}

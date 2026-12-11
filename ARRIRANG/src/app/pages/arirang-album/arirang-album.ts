import { Component, OnInit, inject, signal } from '@angular/core';
import { Album } from '../../core/models/borahae.models';
import { ApiDataService } from '../../core/services/api-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { environment } from '../../../environments/environment';

@Component({
  selector: 'app-arirang-album',
  imports: [],
  templateUrl: './arirang-album.html',
  styleUrl: './arirang-album.scss',
})
export class ArirangAlbum implements OnInit {
  private readonly api = inject(ApiDataService);
  private readonly notifications = inject(NotificationService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly albums = signal<Album[]>([]);
  readonly editions = ['Standard Edition', 'Vinyl Edition', 'Special Concept Edition'];

  ngOnInit(): void {
    if (!this.apiMode) return;
    this.loading.set(true);
    this.api.getAlbums().subscribe({
      next: albums => { this.albums.set(albums); this.loading.set(false); },
      error: error => {
        this.loading.set(false);
        this.notifications.error(`Album data could not be loaded (HTTP ${error.status || 'network error'}).`);
      },
    });
  }
}

import { Component, OnInit, signal, inject } from '@angular/core';
import { BtsMember } from '../../core/models/borahae.models';
import { ApiDataService } from '../../core/services/api-data.service';
import { NotificationService } from '../../core/services/notification.service';
import { environment } from '../../../environments/environment';

interface MemberCard {
  id: number | string;
  name: string;
  role: string;
  description: string;
  imageUrl?: string | null;
}

@Component({
  selector: 'app-bts-members',
  imports: [],
  templateUrl: './bts-members.html',
  styleUrl: './bts-members.scss',
})
export class BtsMembers implements OnInit {
  private readonly api = inject(ApiDataService);
  private readonly notifications = inject(NotificationService);
  readonly apiMode = environment.dataSource === 'api';
  readonly loading = signal(false);
  readonly selectedMember = signal<MemberCard | null>(null);
  readonly members = signal<MemberCard[]>(this.apiMode ? [] : [
    { id: 'rm', name: 'RM', role: 'Leader / Rapper', description: 'The leader and a key creative voice for BTS.' },
    { id: 'jin', name: 'Jin', role: 'Vocalist', description: 'Vocalist known for his expressive tone and stage presence.' },
    { id: 'suga', name: 'SUGA', role: 'Rapper / Producer', description: 'Rapper and producer with an acclaimed solo career.' },
    { id: 'jhope', name: 'j-hope', role: 'Rapper / Performer', description: 'Rapper and dancer recognized for energetic performances.' },
    { id: 'jimin', name: 'Jimin', role: 'Vocalist / Dancer', description: 'Vocalist and dancer with an elegant performance style.' },
    { id: 'v', name: 'V', role: 'Vocalist', description: 'Vocalist known for a distinctive voice and visual artistry.' },
    { id: 'jungkook', name: 'Jung Kook', role: 'Vocalist / Performer', description: 'The youngest member and central vocalist and performer.' },
  ]);

  ngOnInit(): void {
    if (!this.apiMode) return;
    this.loading.set(true);
    this.api.getMembers().subscribe({
      next: members => {
        this.members.set(members.map(member => this.toCard(member)));
        this.loading.set(false);
      },
      error: error => {
        this.loading.set(false);
        this.notifications.error(`BTS member profiles could not be loaded (HTTP ${error.status || 'network error'}).`);
      },
    });
  }

  showProfile(member: MemberCard): void {
    this.selectedMember.set(member);
  }

  closeProfile(): void {
    this.selectedMember.set(null);
  }

  private toCard(member: BtsMember): MemberCard {
    return {
      id: member.id,
      name: member.stageName || member.name,
      role: member.position || 'BTS member',
      description: member.description,
      imageUrl: member.imageUrl,
    };
  }
}

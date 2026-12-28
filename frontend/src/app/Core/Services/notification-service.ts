import { HttpClient } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { UserNotifications } from '../../Models/notification';

@Service()
export class NotificationService {
  private http = inject(HttpClient);
  private baseUrl = `${environment.apiUrl}/Notifications`;

  private count = signal(0);
  readonly unreadCount = this.count.asReadonly();

  getMine() {
    return this.http.get<UserNotifications>(this.baseUrl).pipe(tap((r) => this.count.set(r.unreadCount)));
  }

  refreshCount() {
    this.http.get<{ unreadCount: number }>(`${this.baseUrl}/unread-count`).subscribe({
      next: (r) => this.count.set(r.unreadCount),
      error: () => {},
    });
  }

  setUnreadCount(n: number) {
    this.count.set(Math.max(0, n));
  }

  markRead(id: number) {
    return this.http.patch<void>(`${this.baseUrl}/${id}/read`, {}).pipe(tap(() => this.refreshCount()));
  }

  markAllRead() {
    return this.http.patch<void>(`${this.baseUrl}/read-all`, {}).pipe(tap(() => this.count.set(0)));
  }
}

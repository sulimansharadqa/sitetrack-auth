import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NotificationService } from '../../../Core/Services/notification-service';

@Component({
  imports: [RouterLink],
  selector: 'app-notification-bell',
  styleUrl: './notification-bell.css',
  templateUrl: './notification-bell.html',
})
export class NotificationBell implements OnInit {
  notifications = inject(NotificationService);
  private destroyRef = inject(DestroyRef);

  ngOnInit(): void {
    this.notifications.refreshCount();
    // Ask again every minute while the page is visible.
    const timer = setInterval(() => {
      if (!document.hidden && navigator.onLine) this.notifications.refreshCount();
    }, 60_000);
    this.destroyRef.onDestroy(() => clearInterval(timer));
  }
}

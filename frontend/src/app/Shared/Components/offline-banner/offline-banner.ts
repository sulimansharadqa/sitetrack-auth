import { DOCUMENT } from '@angular/common';
import { Component, effect, inject } from '@angular/core';
import { NetworkService } from '../../../Core/Services/network-service';

@Component({
  imports: [],
  selector: 'app-offline-banner',
  styleUrl: './offline-banner.css',
  templateUrl: './offline-banner.html',
})
export class OfflineBanner {
  network = inject(NetworkService);
  private document = inject(DOCUMENT);

  constructor() {
    // The template styles show the banner only under body.offline.
    effect(() => this.document.body.classList.toggle('offline', !this.network.online()));
  }
}

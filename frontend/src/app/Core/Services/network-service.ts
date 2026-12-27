import { isPlatformBrowser } from '@angular/common';
import { Service, signal, inject, PLATFORM_ID } from '@angular/core';

@Service()
export class NetworkService {
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private state = signal(this.isBrowser ? navigator.onLine : true);
  readonly online = this.state.asReadonly();

  constructor() {
    if (!this.isBrowser) return;
    window.addEventListener('online', () => this.state.set(true));
    window.addEventListener('offline', () => this.state.set(false));
  }
}

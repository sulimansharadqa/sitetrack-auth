import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { OfflineBanner } from './Shared/Components/offline-banner/offline-banner';
import { ToastContainer } from './Shared/Components/toast-container/toast-container';

@Component({
  imports: [RouterOutlet, ToastContainer, OfflineBanner],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {}

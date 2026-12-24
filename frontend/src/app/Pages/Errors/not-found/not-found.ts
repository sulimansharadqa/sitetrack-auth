import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../Core/Services/auth-service';

@Component({
  imports: [RouterLink],
  selector: 'app-not-found',
  styleUrl: './not-found.css',
  templateUrl: './not-found.html',
})
export class NotFound {
  auth = inject(AuthService);
  page = inject(Router).url;
  email = this.auth.currentSession()?.email ?? '';

  copy() {
    navigator.clipboard.writeText(`Page: ${this.page}\nSigned in as ${this.email}`);
  }
}

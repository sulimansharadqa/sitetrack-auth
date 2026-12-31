import { HttpClient } from '@angular/common/http';
import { isPlatformBrowser } from '@angular/common';
import { computed, inject, Service, signal, PLATFORM_ID } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse, RegisterRequest, ResetPasswordRequest } from '../../Models/auth';

const KEY = 'session';

// The middle part of a JWT is Base64 JSON.
function readToken(token: string): Record<string, unknown> | null {
  try {
    const part = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    return JSON.parse(atob(part));
  } catch {
    return null;
  }
}

@Service()
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  private baseUrl = `${environment.apiUrl}/Auth`;

  // The server has no localStorage, so only read it in the browser.
  private isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private session = signal<LoginResponse | null>(this.isBrowser ? JSON.parse(localStorage.getItem(KEY) ?? 'null') : null);
  readonly currentSession = this.session.asReadonly();

  private payload = computed(() => {
    const token = this.session()?.token;
    return token ? readToken(token) : null;
  });

  readonly userId = computed(() => {
    const p = this.payload();
    return Number(p?.['nameid'] ?? p?.['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] ?? 0);
  });
  readonly fullName = computed(() => this.session()?.fullName ?? '');
  readonly role = computed(() => this.session()?.role ?? null);
  readonly isAdmin = computed(() => this.role() === 'Admin');
  readonly isManager = computed(() => this.role() === 'Project Manager');
  readonly isEngineer = computed(() => this.role() === 'Site Engineer');

  login(body: LoginRequest) {
    return this.http.post<LoginResponse>(`${this.baseUrl}/login`, body).pipe(
      tap((response) => {
        this.session.set(response);
        localStorage.setItem(KEY, JSON.stringify(response));
      }),
    );
  }

  register(body: RegisterRequest) {
    return this.http.post<void>(`${this.baseUrl}/register`, body);
  }

  forgotPassword(email: string) {
    return this.http.post<void>(`${this.baseUrl}/forgot-password`, { email });
  }

  resetPassword(body: ResetPasswordRequest) {
    return this.http.post<void>(`${this.baseUrl}/reset-password`, body);
  }

  isLoggedIn(): boolean {
    const exp = Number(this.payload()?.['exp'] ?? 0);
    return exp * 1000 > Date.now();
  }

  getToken(): string | null {
    return this.isLoggedIn() ? this.session()!.token : null;
  }

  homeUrl(): string {
    return this.isEngineer() ? '/tasks/my' : '/dashboard';
  }

  logout(): void {
    this.session.set(null);
    localStorage.removeItem(KEY);
    this.router.navigate(['/login']);
  }
}
import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import {
  AuthUser,
  LoginRequest,
  LoginResponse,
  RegisterRequest,
  RegisterResponse,
} from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiBaseUrl = 'http://localhost:5102/api';
  private readonly tokenKey = 'ecommerce_access_token';
  private readonly userKey = 'ecommerce_auth_user';

  private readonly userSignal = signal<AuthUser | null>(this.loadUser());
  readonly currentUser = this.userSignal.asReadonly();

  register(payload: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(
      `${this.apiBaseUrl}/Auth/register`, payload
    );
  }

  login(payload: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(
      `${this.apiBaseUrl}/Auth/login`, payload
    ).pipe(
      tap(response => {
        const user: AuthUser = {
          userId: response.userId,
          customerId: response.customerId,
          email: response.email,
          role: response.role,
        };

        sessionStorage.setItem(this.tokenKey, response.accessToken);
        sessionStorage.setItem(this.userKey, JSON.stringify(user));
        this.userSignal.set(user);
      })
    );
  }

  logout(): void {
    sessionStorage.removeItem(this.tokenKey);
    sessionStorage.removeItem(this.userKey);
    this.userSignal.set(null);
  }

  getAccessToken(): string | null {
    return sessionStorage.getItem(this.tokenKey);
  }

  isAuthenticated(): boolean {
    return !!this.getAccessToken();
  }

  hasRole(role: string): boolean {
    return this.currentUser()?.role === role;
  }

  private loadUser(): AuthUser | null {
    const storedUser = sessionStorage.getItem(this.userKey);

    if (!storedUser) return null;

    try {
      return JSON.parse(storedUser) as AuthUser;
    } catch {
      sessionStorage.removeItem(this.userKey);
      sessionStorage.removeItem(this.tokenKey);
      return null;
    }
  }
}

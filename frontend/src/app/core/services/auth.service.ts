import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse, RegisterRequest, UserInfo, UserRole } from '../models/leave.models';

const TOKEN_KEY = 'leaveease_jwt';
const USER_KEY = 'leaveease_user';
const EXPIRY_KEY = 'leaveease_exp';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly currentUserSubject = new BehaviorSubject<UserInfo | null>(this.loadStoredUser());
  readonly currentUser$ = this.currentUserSubject.asObservable();

  private readonly userSignal = signal<UserInfo | null>(this.loadStoredUser());
  readonly user = this.userSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.userSignal() !== null && this.hasValidToken());
  readonly isManager = computed(() => this.userSignal()?.role === 'Manager');

  login(payload: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiBaseUrl}/auth/login`, payload).pipe(
      tap((response) => this.persistSession(response))
    );
  }

  register(payload: RegisterRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiBaseUrl}/auth/register`, payload).pipe(
      tap((response) => this.persistSession(response))
    );
  }

  private persistSession(response: LoginResponse): void {
    localStorage.setItem(TOKEN_KEY, response.token);
    localStorage.setItem(EXPIRY_KEY, response.expiresAtUtc);
    localStorage.setItem(USER_KEY, JSON.stringify(response.user));
    this.currentUserSubject.next(response.user);
    this.userSignal.set(response.user);
  }

  logout(redirectToLogin = true): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(EXPIRY_KEY);
    localStorage.removeItem(USER_KEY);
    this.currentUserSubject.next(null);
    this.userSignal.set(null);
    if (redirectToLogin) {
      void this.router.navigate(['/login']);
    }
  }

  getToken(): string | null {
    if (!this.hasValidToken()) {
      return null;
    }
    return localStorage.getItem(TOKEN_KEY);
  }

  hasRole(allowedRoles: UserRole[]): boolean {
    const user = this.userSignal();
    return !!user && allowedRoles.includes(user.role);
  }

  private hasValidToken(): boolean {
    const token = localStorage.getItem(TOKEN_KEY);
    const exp = localStorage.getItem(EXPIRY_KEY);
    if (!token || !exp) {
      return false;
    }
    return new Date(exp).getTime() > Date.now();
  }

  private loadStoredUser(): UserInfo | null {
    if (!this.hasValidToken()) {
      return null;
    }
    const raw = localStorage.getItem(USER_KEY);
    if (!raw) {
      return null;
    }
    try {
      return JSON.parse(raw) as UserInfo;
    } catch {
      return null;
    }
  }
}

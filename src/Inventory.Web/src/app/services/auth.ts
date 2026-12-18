import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { ENDPOINTS } from '../constants';
import { tap } from 'rxjs';

export interface LoginRequest {
  username: string;
  password: string;
}

export interface LoginResponse {
  token: string;
  expiresAtUtc: string;
  username: string;
  fullName: string;
  role: string;
}

export interface Session {
  username: string;
  fullName: string;
  role: string;
  expiresAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class Auth {
  private http = inject(HttpClient);
  private url = ENDPOINTS.login;
  private readonly tokenKey = 'token';
  private readonly userKey = 'user';

  private _user = signal<Session | null>(this.leerUsuario());
  readonly user = this._user.asReadonly();

  login(data: LoginRequest) {
    return this.http.post<LoginResponse>(this.url, data).pipe(
      tap(res => {
        const session: Session = {
          username: res.username,
          fullName: res.fullName,
          role: res.role,
          expiresAtUtc: res.expiresAtUtc
        };
        localStorage.setItem(this.tokenKey, res.token);
        localStorage.setItem(this.userKey, JSON.stringify(session));
        this._user.set(session);
        localStorage.setItem(this.tokenKey, res.token)
      })
    );
  }

  private leerUsuario(): Session | null {
    try {
      const raw = localStorage.getItem(this.userKey);
      if (!raw) return null;
      const s = JSON.parse(raw) as Session;
      return new Date(s.expiresAtUtc) > new Date() ? s : null;
    } catch {
      return null;
    }
  }

  get token() {
    return localStorage.getItem(this.tokenKey);
  }

  get isLoggedIn() {
    return this._user() !== null && !!this.token;
  }

  logout() {
    localStorage.removeItem(this.tokenKey);
    localStorage.removeItem(this.userKey);
    this._user.set(null);
  }
}

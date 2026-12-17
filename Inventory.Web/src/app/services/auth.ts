import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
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

@Injectable({ providedIn: 'root' })
export class Auth {
  private http = inject(HttpClient);
  private url = ENDPOINTS.login;
  private readonly key = 'token';

  login(data: LoginRequest) {
    return this.http.post<LoginResponse>(this.url, data).pipe(
      tap(res => localStorage.setItem(this.key, res.token))
    );
  }

  get token() {
    return localStorage.getItem(this.key);
  }

  get isLoggedIn() {
    return !!this.token;
  }

  logout() {
    localStorage.removeItem(this.key);
  }
}

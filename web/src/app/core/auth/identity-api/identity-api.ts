import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { Session } from '../session/session';

export interface RegisterUserRequest {
  readonly name: string;
  readonly email: string;
  readonly password: string;
}

export interface CreateSessionRequest {
  readonly email: string;
  readonly password: string;
}

@Injectable({ providedIn: 'root' })
export class IdentityApi {
  private readonly http = inject(HttpClient);

  register(request: RegisterUserRequest): Observable<Session> {
    return this.http.post<Session>('/api/users', request);
  }

  logIn(request: CreateSessionRequest): Observable<Session> {
    return this.http.post<Session>('/api/sessions', request);
  }
}

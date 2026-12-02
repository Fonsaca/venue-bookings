import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { authInterceptor } from './auth-interceptor';
import { SessionStore } from '../session/session-store';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let store: SessionStore;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    store = TestBed.inject(SessionStore);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  function logIn(): void {
    store.start({
      token: 'token-of-ava',
      expiresAt: new Date(Date.now() + 60 * 60_000).toISOString(),
      user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
    });
  }

  it('sends the token as a Bearer header when logged in', () => {
    logIn();

    http.get('/api/users/me').subscribe();

    expect(backend.expectOne('/api/users/me').request.headers.get('Authorization')).toBe(
      'Bearer token-of-ava',
    );
  });

  it('sends no Authorization header when logged out', () => {
    http.get('/api/rooms').subscribe();

    expect(backend.expectOne('/api/rooms').request.headers.has('Authorization')).toBe(false);
  });

  it('never sends the token to another site', () => {
    logIn();

    http.get('https://example.com/api/users/me').subscribe();

    expect(
      backend.expectOne('https://example.com/api/users/me').request.headers.has('Authorization'),
    ).toBe(false);
  });

  it('ends the session and goes to login when the API answers 401', () => {
    logIn();

    http.get('/api/users/me').subscribe({ error: () => undefined });
    backend.expectOne('/api/users/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(store.isActive()).toBe(false);
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/login');
  });

  it('keeps the session on other errors', () => {
    logIn();

    http.get('/api/users/me').subscribe({ error: () => undefined });
    backend.expectOne('/api/users/me').flush(null, { status: 500, statusText: 'Server Error' });

    expect(store.isActive()).toBe(true);
  });
});

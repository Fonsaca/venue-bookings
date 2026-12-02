import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Route,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';

import { guestGuard, loggedInGuard } from './auth-guards';
import { SessionStore } from '../session/session-store';

describe('auth guards', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
  });

  function logIn(): void {
    TestBed.inject(SessionStore).start({
      token: 'token-of-ava',
      expiresAt: new Date(Date.now() + 60 * 60_000).toISOString(),
      user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
    });
  }

  function runLoggedInGuard(): boolean | UrlTree {
    return TestBed.runInInjectionContext(() => loggedInGuard({} as Route, [])) as boolean | UrlTree;
  }

  function runGuestGuard(): boolean | UrlTree {
    return TestBed.runInInjectionContext(() =>
      guestGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    ) as boolean | UrlTree;
  }

  function urlOf(result: boolean | UrlTree): string {
    return TestBed.inject(Router).serializeUrl(result as UrlTree);
  }

  it('sends an anonymous visitor of a booking screen to login', () => {
    expect(urlOf(runLoggedInGuard())).toBe('/login');
  });

  it('lets a logged-in coordinator open booking screens', () => {
    logIn();

    expect(runLoggedInGuard()).toBe(true);
  });

  it('lets an anonymous visitor open login and register', () => {
    expect(runGuestGuard()).toBe(true);
  });

  it('sends a logged-in coordinator away from login and register to Bookings', () => {
    logIn();

    expect(urlOf(runGuestGuard())).toBe('/bookings');
  });
});

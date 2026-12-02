import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Session } from './session';
import { SessionStore, storedSessionKey } from './session-store';

function sessionExpiringIn(minutes: number): Session {
  return {
    token: 'token-of-ava',
    expiresAt: new Date(Date.now() + minutes * 60_000).toISOString(),
    user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
  };
}

describe('SessionStore', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
  });

  it('keeps the session in local storage when it starts', () => {
    const session = sessionExpiringIn(60);

    TestBed.inject(SessionStore).start(session);

    expect(JSON.parse(localStorage.getItem(storedSessionKey)!)).toEqual(session);
  });

  it('is active with the token and user while the session has not expired', () => {
    const store = TestBed.inject(SessionStore);

    store.start(sessionExpiringIn(1));

    expect(store.isActive()).toBe(true);
    expect(store.token()).toBe('token-of-ava');
    expect(store.currentUser()?.name).toBe('Ava Collins');
  });

  it('restores a stored session after a page reload', () => {
    localStorage.setItem(storedSessionKey, JSON.stringify(sessionExpiringIn(30)));

    const store = TestBed.inject(SessionStore);

    expect(store.isActive()).toBe(true);
    expect(store.currentUser()?.email).toBe('ava@venue.test');
  });

  it('ends an expired session and forgets it', () => {
    localStorage.setItem(storedSessionKey, JSON.stringify(sessionExpiringIn(-1)));
    const store = TestBed.inject(SessionStore);

    expect(store.isActive()).toBe(false);
    expect(store.token()).toBeNull();
    expect(store.currentUser()).toBeNull();
    expect(localStorage.getItem(storedSessionKey)).toBeNull();
  });

  it('ignores a corrupted stored session', () => {
    localStorage.setItem(storedSessionKey, '{not json');

    expect(TestBed.inject(SessionStore).isActive()).toBe(false);
    expect(localStorage.getItem(storedSessionKey)).toBeNull();
  });

  it('ignores a stored session without a valid expiry', () => {
    localStorage.setItem(
      storedSessionKey,
      JSON.stringify({ ...sessionExpiringIn(60), expiresAt: 'not a date' }),
    );

    expect(TestBed.inject(SessionStore).isActive()).toBe(false);
    expect(localStorage.getItem(storedSessionKey)).toBeNull();
  });

  it('ignores a stored value that is not a session', () => {
    localStorage.setItem(storedSessionKey, JSON.stringify({ token: 42 }));

    expect(TestBed.inject(SessionStore).currentUser()).toBeNull();
    expect(localStorage.getItem(storedSessionKey)).toBeNull();
  });

  describe('when the 60 minutes run out', () => {
    beforeEach(() => vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] }));
    afterEach(() => vi.useRealTimers());

    it('ends the session at expiry and goes to login', () => {
      const store = TestBed.inject(SessionStore);
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      store.start(sessionExpiringIn(60));

      vi.advanceTimersByTime(59 * 60_000);
      expect(store.isActive()).toBe(true);

      vi.advanceTimersByTime(2 * 60_000);
      expect(store.currentUser()).toBeNull();
      expect(localStorage.getItem(storedSessionKey)).toBeNull();
      expect(navigate).toHaveBeenCalledWith('/login');
    });

    it('also ends a session restored after a reload when it expires', () => {
      localStorage.setItem(storedSessionKey, JSON.stringify(sessionExpiringIn(10)));
      const store = TestBed.inject(SessionStore);
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

      vi.advanceTimersByTime(10 * 60_000);

      expect(store.currentUser()).toBeNull();
      expect(navigate).toHaveBeenCalledWith('/login');
    });
  });

  it('clears the session and goes to login on log out', () => {
    const store = TestBed.inject(SessionStore);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    store.start(sessionExpiringIn(60));

    store.end();

    expect(store.isActive()).toBe(false);
    expect(localStorage.getItem(storedSessionKey)).toBeNull();
    expect(navigate).toHaveBeenCalledWith('/login');
  });
});

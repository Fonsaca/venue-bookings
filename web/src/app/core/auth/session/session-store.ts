import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';

import { Session } from './session';

export const storedSessionKey = 'venue-bookings.session';

@Injectable({ providedIn: 'root' })
export class SessionStore {
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(null);
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;

  readonly currentUser = computed(() => this.session()?.user ?? null);

  constructor() {
    const stored = readStoredSession();
    if (stored !== null && !hasExpired(stored)) {
      this.keep(stored);
    } else {
      localStorage.removeItem(storedSessionKey);
    }
  }

  start(session: Session): void {
    localStorage.setItem(storedSessionKey, JSON.stringify(session));
    this.keep(session);
  }

  isActive(): boolean {
    const session = this.session();
    if (session !== null && hasExpired(session)) {
      this.clear();
      return false;
    }
    return session !== null;
  }

  token(): string | null {
    return this.isActive() ? (this.session()?.token ?? null) : null;
  }

  end(): void {
    this.clear();
    void this.router.navigateByUrl('/login');
  }

  private keep(session: Session): void {
    clearTimeout(this.expiryTimer);
    this.session.set(session);
    this.expiryTimer = setTimeout(() => this.end(), Date.parse(session.expiresAt) - Date.now());
  }

  private clear(): void {
    clearTimeout(this.expiryTimer);
    localStorage.removeItem(storedSessionKey);
    this.session.set(null);
  }
}

function hasExpired(session: Session): boolean {
  return !(Date.parse(session.expiresAt) > Date.now());
}

function readStoredSession(): Session | null {
  try {
    const stored: unknown = JSON.parse(localStorage.getItem(storedSessionKey) ?? 'null');
    return isSession(stored) ? stored : null;
  } catch {
    return null;
  }
}

function isSession(value: unknown): value is Session {
  const candidate = value as Partial<Session> | null;
  return (
    typeof candidate?.token === 'string' &&
    typeof candidate.expiresAt === 'string' &&
    typeof candidate.user?.name === 'string'
  );
}

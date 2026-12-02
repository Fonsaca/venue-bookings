import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { SessionStore } from '../../../core/auth/session/session-store';
import { Bookings } from './bookings';

describe('Bookings', () => {
  it('welcomes the logged-in coordinator by name', async () => {
    localStorage.clear();
    TestBed.configureTestingModule({ imports: [Bookings], providers: [provideRouter([])] });
    TestBed.inject(SessionStore).start({
      token: 'token-of-ava',
      expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
      user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
    });

    const fixture = TestBed.createComponent(Bookings);
    await fixture.whenStable();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Welcome, Ava Collins');
  });
});

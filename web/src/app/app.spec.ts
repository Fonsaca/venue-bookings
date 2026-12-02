import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { App } from './app';
import { SessionStore } from './core/auth/session/session-store';

describe('App', () => {
  it('shows the application name in the header', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([])],
    }).compileComponents();

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();

    const header = (fixture.nativeElement as HTMLElement).querySelector('header');
    expect(header?.textContent).toContain('Venue Bookings');
  });

  describe('header session', () => {
    beforeEach(() => {
      localStorage.clear();
      TestBed.configureTestingModule({ imports: [App], providers: [provideRouter([])] });
      vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    });

    async function render(): Promise<HTMLElement> {
      const fixture = TestBed.createComponent(App);
      await fixture.whenStable();
      return fixture.nativeElement as HTMLElement;
    }

    function logIn(): void {
      TestBed.inject(SessionStore).start({
        token: 'token-of-ava',
        expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
        user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
      });
    }

    it('shows no user and no Log out when nobody is logged in', async () => {
      const page = await render();

      expect(page.querySelector('[data-testid="current-user"]')).toBeNull();
      expect(page.textContent).not.toContain('Log out');
    });

    it('shows the logged-in coordinator and a Log out button', async () => {
      logIn();

      const page = await render();

      expect(page.querySelector('[data-testid="current-user"]')?.textContent).toContain(
        'Ava Collins',
      );
      expect(page.textContent).toContain('Log out');
    });

    it('ends the session and goes to login on Log out', async () => {
      logIn();
      const page = await render();

      page.querySelector<HTMLButtonElement>('header button')!.click();

      expect(TestBed.inject(SessionStore).isActive()).toBe(false);
      expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/login');
    });

    it('hides the coordinator and Log out once the session expires', async () => {
      vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout', 'Date'] });
      try {
        logIn();
        const fixture = TestBed.createComponent(App);
        fixture.detectChanges();

        vi.advanceTimersByTime(61 * 60_000);
        fixture.detectChanges();

        const page = fixture.nativeElement as HTMLElement;
        expect(page.querySelector('[data-testid="current-user"]')).toBeNull();
        expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/login');
      } finally {
        vi.useRealTimers();
      }
    });
  });
});

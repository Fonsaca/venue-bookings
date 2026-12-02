import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { SessionStore } from '../../../core/auth/session/session-store';
import { Login } from './login';

describe('Login', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<Login>;
  let page: HTMLElement;

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    fixture = TestBed.createComponent(Login);
    await fixture.whenStable();
    page = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => backend.verify());

  function submit(email: string, password: string): void {
    type(page.querySelector<HTMLInputElement>('#email')!, email);
    type(page.querySelector<HTMLInputElement>('#password')!, password);
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
  }

  function errorsOf(field: string): string | undefined {
    return page.querySelector(`[data-field-errors="${field}"]`)?.textContent?.trim();
  }

  it('starts the session and opens Bookings with the right credentials', () => {
    submit('ava@venue.test', 'correct-horse');

    const request = backend.expectOne('/api/sessions');
    expect(request.request.body).toEqual({ email: 'ava@venue.test', password: 'correct-horse' });
    request.flush({
      token: 'token-of-ava',
      expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
      user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
    });

    expect(TestBed.inject(SessionStore).isActive()).toBe(true);
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/bookings');
  });

  it('shows the generic message the API returns for wrong credentials', async () => {
    submit('ava@venue.test', 'wrong-horse');

    backend
      .expectOne('/api/sessions')
      .flush({ detail: 'Invalid email or password.' }, { status: 401, statusText: 'Unauthorized' });
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="form-error"]')?.textContent).toContain(
      'Invalid email or password.',
    );
    expect(TestBed.inject(SessionStore).isActive()).toBe(false);
  });

  it('shows "required" under each empty field', async () => {
    submit('', '');

    backend
      .expectOne('/api/sessions')
      .flush(
        { errors: { email: ['Email is required.'], password: ['Password is required.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(errorsOf('email')).toBe('Email is required.');
    expect(errorsOf('password')).toBe('Password is required.');
    expect(page.querySelector('[data-testid="form-error"]')).toBeNull();
  });

  it('shows a retry message when the server cannot be reached', async () => {
    submit('ava@venue.test', 'correct-horse');

    backend.expectOne('/api/sessions').flush(null, { status: 502, statusText: 'Bad Gateway' });
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="form-error"]')?.textContent).toContain('Try again');
  });
});

function type(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

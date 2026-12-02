import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { SessionStore } from '../../../core/auth/session/session-store';
import { Register } from './register';

describe('Register', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<Register>;
  let page: HTMLElement;

  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      imports: [Register],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    fixture = TestBed.createComponent(Register);
    await fixture.whenStable();
    page = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => backend.verify());

  function submit(name: string, email: string, password: string): void {
    type(page.querySelector<HTMLInputElement>('#name')!, name);
    type(page.querySelector<HTMLInputElement>('#email')!, email);
    type(page.querySelector<HTMLInputElement>('#password')!, password);
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
  }

  function errorsOf(field: string): string | undefined {
    return page.querySelector(`[data-field-errors="${field}"]`)?.textContent?.trim();
  }

  it('logs the new coordinator in and opens Bookings', () => {
    submit('Ava Collins', 'ava@venue.test', 'correct-horse');

    const request = backend.expectOne('/api/users');
    expect(request.request.body).toEqual({
      name: 'Ava Collins',
      email: 'ava@venue.test',
      password: 'correct-horse',
    });
    request.flush(
      {
        token: 'token-of-ava',
        expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
        user: { id: 'ava-id', name: 'Ava Collins', email: 'ava@venue.test' },
      },
      { status: 201, statusText: 'Created' },
    );

    expect(TestBed.inject(SessionStore).currentUser()?.name).toBe('Ava Collins');
    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/bookings');
  });

  it('shows each server error under its own field', async () => {
    submit('Ava Collins', 'ava@venue.test', 'short');

    backend.expectOne('/api/users').flush(
      {
        errors: {
          email: ['Email already registered.'],
          password: ['Password must have at least 8 characters.'],
        },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(errorsOf('name')).toBe('');
    expect(errorsOf('email')).toBe('Email already registered.');
    expect(errorsOf('password')).toBe('Password must have at least 8 characters.');
    expect(TestBed.inject(SessionStore).isActive()).toBe(false);
  });

  it('clears old errors when the form is sent again', async () => {
    submit('', 'ava@venue.test', 'correct-horse');
    backend
      .expectOne('/api/users')
      .flush(
        { errors: { name: ['Name is required.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    submit('Ava Collins', 'ava@venue.test', 'correct-horse');
    await fixture.whenStable();

    expect(errorsOf('name')).toBe('');
    backend.expectOne('/api/users');
  });
});

function type(input: HTMLInputElement, value: string): void {
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

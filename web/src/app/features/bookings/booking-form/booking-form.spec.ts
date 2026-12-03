import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { Booking } from '../bookings-api/booking';
import { sampleBooking, sampleRooms } from '../bookings-api/booking-samples';
import { BookingForm } from './booking-form';

describe('BookingForm', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<BookingForm>;
  let page: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [BookingForm],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  });

  afterEach(() => backend.verify());

  async function open(booking?: Booking): Promise<void> {
    fixture = TestBed.createComponent(BookingForm);
    if (booking) {
      fixture.componentRef.setInput('id', booking.id);
    }
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    if (booking) {
      backend.expectOne(`/api/bookings/${booking.id}`).flush(booking);
    }
    await fixture.whenStable();
    page = fixture.nativeElement as HTMLElement;
  }

  function type(id: string, value: string): void {
    const input = page.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function errorsOf(field: string): string | undefined {
    return page.querySelector(`[data-field-errors="${field}"]`)?.textContent?.trim();
  }

  it('creates a booking and goes back to the list', async () => {
    await open();
    type('eventName', 'Harper wedding');
    type('clientName', 'Olivia Harper');
    fixture.componentInstance['form'].patchValue({
      date: new Date(2026, 2, 14),
      start: '10:00',
      end: '14:30',
    });
    page.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = backend.expectOne('/api/bookings');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toMatchObject({
      eventName: 'Harper wedding',
      clientEmail: null,
      date: '2026-03-14',
      start: '10:00:00',
      end: '14:30:00',
    });
    request.flush(sampleBooking());

    expect(TestBed.inject(Router).navigateByUrl).toHaveBeenCalledWith('/bookings');
  });

  it('fills in the room, day and times chosen in the day view', async () => {
    fixture = TestBed.createComponent(BookingForm);
    fixture.componentRef.setInput('roomId', 'boardroom');
    fixture.componentRef.setInput('date', '2026-03-14');
    fixture.componentRef.setInput('start', '15:30');
    fixture.componentRef.setInput('end', '16:30');
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    await fixture.whenStable();

    const value = fixture.componentInstance['form'].getRawValue();
    expect(value.roomId).toBe('boardroom');
    expect(value.date).toEqual(new Date(2026, 2, 14));
    expect(value.start).toBe('15:30');
    expect(value.end).toBe('16:30');
  });

  it('shows each server field error under its field', async () => {
    await open();
    page.querySelector('form')!.dispatchEvent(new Event('submit'));

    backend.expectOne('/api/bookings').flush(
      {
        errors: {
          eventName: ['Event name is required.'],
          guests: ['Boardroom holds up to 20 guests.'],
        },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(errorsOf('eventName')).toBe('Event name is required.');
    expect(errorsOf('guests')).toBe('Boardroom holds up to 20 guests.');
  });

  it('removes a field error as soon as that field is changed', async () => {
    await open();
    page.querySelector('form')!.dispatchEvent(new Event('submit'));
    backend
      .expectOne('/api/bookings')
      .flush(
        { errors: { eventName: ['Event name is required.'], guests: ['Guests is required.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    type('eventName', 'Harper wedding');
    await fixture.whenStable();

    expect(errorsOf('eventName')).toBe('');
    expect(errorsOf('guests')).toBe('Guests is required.');
  });

  it('offers start and end times every 15 minutes with AM and PM', async () => {
    await open();

    const options = fixture.componentInstance['timeOptions']();
    expect(options[0]).toEqual({ value: '00:00', label: '12:00 AM' });
    expect(options).toContainEqual({ value: '14:45', label: '2:45 PM' });
    expect(options.at(-1)).toEqual({ value: '23:59', label: '11:59 PM' });
  });

  it('shows the clash message when the room is taken', async () => {
    await open(
      sampleBooking({ status: 'Tentative', nextStatuses: ['Confirmed', 'Completed', 'Cancelled'] }),
    );
    page.querySelector('form')!.dispatchEvent(new Event('submit'));

    backend
      .expectOne('/api/bookings/booking-1')
      .flush(
        { detail: 'Main Hall is reserved 10:00–14:00.' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="form-error"]')?.textContent).toContain(
      'Main Hall is reserved 10:00–14:00.',
    );
  });

  it('offers only the statuses the booking may move to and shows the change without reloading', async () => {
    await open(
      sampleBooking({
        status: 'Tentative',
        nextStatuses: ['Confirmed', 'Completed', 'Cancelled'],
        canBeDeleted: false,
      }),
    );

    const actions = [...page.querySelectorAll('[data-testid="status-actions"] [data-status]')].map(
      (action) => action.getAttribute('data-status'),
    );
    expect(actions).toEqual(['Confirmed', 'Completed', 'Cancelled']);
    expect(page.querySelector('[data-testid="when"]')?.textContent).toContain(
      'Main Hall · Mar, 14 2026 · 10:00 AM – 2:00 PM',
    );
    expect(page.querySelector('[data-testid="delete"]')).toBeNull();

    page.querySelector<HTMLElement>('[data-status="Confirmed"] button')!.click();
    const request = backend.expectOne('/api/bookings/booking-1/status');
    expect(request.request.body).toEqual({ status: 'Confirmed' });
    request.flush(
      sampleBooking({
        status: 'Confirmed',
        nextStatuses: ['Completed', 'Cancelled'],
        canBeDeleted: false,
      }),
    );
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="status"]')?.textContent).toContain('Confirmed');
  });

  it('shows why a status change was refused', async () => {
    await open(
      sampleBooking({
        status: 'Confirmed',
        nextStatuses: ['Completed', 'Cancelled'],
        canBeDeleted: false,
      }),
    );

    page.querySelector<HTMLElement>('[data-status="Completed"] button')!.click();
    backend
      .expectOne('/api/bookings/booking-1/status')
      .flush(
        { detail: 'A booking can only be completed once it has ended (2026-03-14 14:00).' },
        { status: 409, statusText: 'Conflict' },
      );
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="status-error"]')?.textContent).toContain(
      'once it has ended',
    );
  });

  it('is read-only once the booking is completed or cancelled', async () => {
    await open(sampleBooking({ status: 'Completed', nextStatuses: [], canBeDeleted: false }));

    expect(page.querySelector('[data-testid="read-only"]')?.textContent).toContain('Completed');
    expect(page.querySelector('[data-testid="save"]')).toBeNull();
    expect(page.querySelector('[data-testid="status-actions"]')).toBeNull();
    expect(page.querySelector<HTMLInputElement>('#eventName')!.disabled).toBe(true);
  });

  it('tells the coordinator when the booking cannot be opened', async () => {
    fixture = TestBed.createComponent(BookingForm);
    fixture.componentRef.setInput('id', 'someone-elses');
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    backend
      .expectOne('/api/bookings/someone-elses')
      .flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[data-testid="load-error"]'),
    ).not.toBeNull();
  });
});

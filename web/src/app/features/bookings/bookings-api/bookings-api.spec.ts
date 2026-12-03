import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { SaveBookingRequest } from './booking';
import { BookingsApi } from './bookings-api';

describe('BookingsApi', () => {
  let api: BookingsApi;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(BookingsApi);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('sends every filter that is set and repeats the status parameter', () => {
    api
      .list({ status: ['Tentative', 'Confirmed'], roomId: 'room-1', from: '2026-03-01', to: null })
      .subscribe();

    const request = backend.expectOne((candidate) => candidate.url === '/api/bookings');
    expect(request.request.params.getAll('status')).toEqual(['Tentative', 'Confirmed']);
    expect(request.request.params.get('roomId')).toBe('room-1');
    expect(request.request.params.get('from')).toBe('2026-03-01');
    expect(request.request.params.has('to')).toBe(false);
    request.flush({ bookings: [], reservedSlots: [] });
  });

  it('sends times with seconds and empty times as null', () => {
    const booking: SaveBookingRequest = {
      eventName: 'Gala',
      clientName: 'Ann Lee',
      clientEmail: null,
      roomId: 'room-1',
      date: '2026-03-14',
      start: '10:00',
      end: '',
      guests: 40,
      notes: null,
    };

    api.create(booking).subscribe();

    const request = backend.expectOne('/api/bookings');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ ...booking, start: '10:00:00', end: null });
    request.flush({});
  });

  it('changes the status with a PUT to the status resource', () => {
    api.changeStatus('booking-1', 'Confirmed').subscribe();

    const request = backend.expectOne('/api/bookings/booking-1/status');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ status: 'Confirmed' });
    request.flush({});
  });
});

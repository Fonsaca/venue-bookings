import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Confirmation, ConfirmationService } from 'primeng/api';

import { BookingFilterStore, noFilters } from '../booking-filter-store/booking-filter-store';
import { sampleBooking, sampleRooms } from '../bookings-api/booking-samples';
import { BookingList } from './booking-list';

describe('BookingList', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<BookingList>;
  let page: HTMLElement;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [BookingList],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
    TestBed.inject(BookingFilterStore).filters.set(noFilters);
  });

  afterEach(() => backend.verify());

  async function open(list: object): Promise<void> {
    fixture = TestBed.createComponent(BookingList);
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    backend.expectOne((request) => request.url === '/api/bookings').flush(list);
    await fixture.whenStable();
    page = fixture.nativeElement as HTMLElement;
  }

  it('shows own bookings with their details and others held rooms only as reserved', async () => {
    await open({
      bookings: [sampleBooking()],
      reservedSlots: [
        {
          roomId: 'boardroom',
          roomName: 'Boardroom',
          date: '2026-03-14',
          start: '09:00:00',
          end: '11:00:00',
        },
      ],
    });

    const rows = page.querySelectorAll('tbody tr');
    expect(rows[0].getAttribute('data-testid')).toBe('reserved-row');
    expect(rows[0].textContent).toContain('Reserved');
    expect(rows[0].textContent).toContain('9:00 AM – 11:00 AM');
    expect(rows[0].textContent).toContain('Mar, 14 2026');
    expect(rows[1].getAttribute('data-testid')).toBe('own-row');
    expect(rows[1].textContent).toContain('Harper wedding');
    expect(rows[1].textContent).toContain('Olivia Harper');
  });

  it('shows an empty state when nothing matches', async () => {
    await open({ bookings: [], reservedSlots: [] });

    expect(page.querySelector('[data-testid="empty"]')?.textContent).toContain('No bookings match');
  });

  it('keeps the chosen filters when the list is opened again', async () => {
    TestBed.inject(BookingFilterStore).filters.set({
      status: ['Confirmed'],
      roomId: 'boardroom',
      from: '2026-03-01',
      to: null,
    });

    fixture = TestBed.createComponent(BookingList);
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    const request = backend.expectOne((candidate) => candidate.url === '/api/bookings');

    expect(request.request.params.getAll('status')).toEqual(['Confirmed']);
    expect(request.request.params.get('roomId')).toBe('boardroom');
    expect(request.request.params.get('from')).toBe('2026-03-01');
    request.flush({ bookings: [], reservedSlots: [] });
  });

  it('offers delete only on leads and deletes after confirmation', async () => {
    await open({
      bookings: [
        sampleBooking(),
        sampleBooking({
          id: 'booking-2',
          status: 'Confirmed',
          canBeDeleted: false,
          start: '15:00:00',
        }),
      ],
      reservedSlots: [],
    });
    const confirmation = fixture.debugElement.injector.get(ConfirmationService);
    vi.spyOn(confirmation, 'confirm').mockImplementation((options: Confirmation) => {
      options.accept?.();
      return confirmation;
    });

    const deleteButtons = page.querySelectorAll<HTMLElement>('[data-testid="delete"] button');
    expect(deleteButtons.length).toBe(1);
    deleteButtons[0].click();

    expect(backend.expectOne('/api/bookings/booking-1').request.method).toBe('DELETE');
  });

  it('shows the reason when the date range is inverted', async () => {
    fixture = TestBed.createComponent(BookingList);
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    backend
      .expectOne((request) => request.url === '/api/bookings')
      .flush(
        { errors: { to: ['The end date must be on or after the start date.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await fixture.whenStable();

    expect(
      (fixture.nativeElement as HTMLElement).querySelector('[data-field-errors="to"]')?.textContent,
    ).toContain('on or after the start date');
  });
});

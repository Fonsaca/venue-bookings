import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { isoDate } from '../bookings-api/booking';
import { sampleBooking, sampleRooms } from '../bookings-api/booking-samples';
import { DayView } from './day-view';

describe('DayView', () => {
  let backend: HttpTestingController;
  let fixture: ComponentFixture<DayView>;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [DayView],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  async function open(list: object): Promise<HTMLElement> {
    fixture = TestBed.createComponent(DayView);
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    const request = backend.expectOne((candidate) => candidate.url === '/api/bookings');
    const today = isoDate(new Date());
    expect(request.request.params.get('from')).toBe(today);
    expect(request.request.params.get('to')).toBe(today);
    request.flush(list);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('shows one column per room with own bookings and reserved blocks', async () => {
    const page = await open({
      bookings: [sampleBooking({ end: '23:30:00' })],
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

    const columns = page.querySelectorAll('[data-testid="room-column"]');
    expect(columns.length).toBe(2);
    expect(columns[0].textContent).toContain('Boardroom');
    expect(columns[0].querySelector('[data-testid="reserved-block"]')?.textContent).toContain(
      '9:00 AM – 11:00 AM',
    );
    const own = columns[1].querySelector('[data-testid="own-block"]')?.textContent;
    expect(own).toContain('Harper wedding');
    expect(own).toContain('10:00 AM – 11:30 PM');
    expect(page.querySelector('[data-testid="empty-day"]')).toBeNull();
  });

  it('opens on the day kept in the address', async () => {
    fixture = TestBed.createComponent(DayView);
    fixture.componentRef.setInput('day', '2026-12-09');
    fixture.detectChanges();
    backend.expectOne('/api/rooms').flush(sampleRooms);
    const request = backend.expectOne((candidate) => candidate.url === '/api/bookings');

    expect(request.request.params.get('from')).toBe('2026-12-09');
    request.flush({ bookings: [], reservedSlots: [] });
  });

  it('moves between room lanes with the previous and next buttons', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });
    const lanes = page.querySelector<HTMLElement>('[data-testid="lanes"]')!;
    lanes.scrollTo = vi.fn();
    const laneName = (): string =>
      page.querySelector('[data-testid="lane-name"]')!.textContent!.replace(/\s+/g, ' ').trim();
    expect(laneName()).toBe('Boardroom 1 of 2');

    page.querySelector<HTMLElement>('[data-testid="next-lane"] button')!.click();
    await fixture.whenStable();

    expect(laneName()).toBe('Main Hall 2 of 2');
    expect(lanes.scrollTo).toHaveBeenCalled();
    expect(
      page.querySelector<HTMLButtonElement>('[data-testid="next-lane"] button')!.disabled,
    ).toBe(true);

    page.querySelector<HTMLElement>('[data-testid="previous-lane"] button')!.click();
    await fixture.whenStable();

    expect(laneName()).toBe('Boardroom 1 of 2');
  });

  it('keeps the lane chosen with a button while the slide is still moving', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });
    const lanes = page.querySelector<HTMLElement>('[data-testid="lanes"]')!;
    lanes.scrollTo = vi.fn();
    Object.defineProperty(lanes, 'clientWidth', { value: 300 });
    const scrollLeft = vi.fn(() => 0);
    Object.defineProperty(lanes, 'scrollLeft', { get: scrollLeft });

    page.querySelector<HTMLElement>('[data-testid="next-lane"] button')!.click();
    lanes.dispatchEvent(new Event('scroll'));
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="lane-name"]')!.textContent).toContain('Main Hall');

    scrollLeft.mockReturnValue(300);
    lanes.dispatchEvent(new Event('scroll'));
    scrollLeft.mockReturnValue(0);
    lanes.dispatchEvent(new Event('scroll'));
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="lane-name"]')!.textContent).toContain('Boardroom');
  });

  it('follows the lane the coordinator swiped to', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });
    const lanes = page.querySelector<HTMLElement>('[data-testid="lanes"]')!;
    Object.defineProperty(lanes, 'clientWidth', { value: 300 });
    Object.defineProperty(lanes, 'scrollLeft', { value: 300 });

    lanes.dispatchEvent(new Event('scroll'));
    await fixture.whenStable();

    expect(page.querySelector('[data-testid="lane-name"]')!.textContent).toContain('Main Hall');
  });

  it('labels the hours with AM and PM', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });

    const hours = [...page.querySelectorAll('.day-view__hour')].map((hour) => hour.textContent);
    expect(hours[0]).toBe('8:00 AM');
    expect(hours).toContain('1:00 PM');
  });

  it('says so when nothing is booked on the day', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });

    expect(page.querySelector('[data-testid="empty-day"]')).not.toBeNull();
  });

  it('starts a booking in the room, day and half hour that was clicked', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    const mainHall = page.querySelectorAll<HTMLElement>('[data-testid="timeline"]')[1];
    mainHall.dispatchEvent(new MouseEvent('click', { clientY: 135, bubbles: true }));

    expect(navigate).toHaveBeenCalledWith(['/bookings/new'], {
      queryParams: { roomId: 'main-hall', date: isoDate(new Date()), start: '10:00', end: '11:00' },
    });
  });

  it('starts a booking at the top of the day from the keyboard', async () => {
    const page = await open({ bookings: [], reservedSlots: [] });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    page
      .querySelectorAll<HTMLElement>('[data-testid="timeline"]')[0]
      .dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    expect(navigate).toHaveBeenCalledWith(['/bookings/new'], {
      queryParams: { roomId: 'boardroom', date: isoDate(new Date()), start: '08:00', end: '09:00' },
    });
  });

  it('opens an existing booking instead of starting a new one when its block is clicked', async () => {
    const page = await open({ bookings: [sampleBooking()], reservedSlots: [] });
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const navigateByUrl = vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    page
      .querySelector<HTMLElement>('[data-testid="own-block"]')!
      .dispatchEvent(new MouseEvent('click', { bubbles: true, cancelable: true }));

    expect(navigate).not.toHaveBeenCalled();
    expect(navigateByUrl.mock.calls[0][0].toString()).toBe('/bookings/booking-1');
  });
});

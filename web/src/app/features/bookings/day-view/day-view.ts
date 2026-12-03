import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  input,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faChevronLeft, faChevronRight, faList, faLock } from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { Message } from 'primeng/message';

import { noFilters } from '../booking-filter-store/booking-filter-store';
import { BookingStatusTag } from '../booking-status-tag/booking-status-tag';
import {
  Booking,
  BookingList,
  dateOf,
  isoDate,
  minutesOf,
  pickerDateFormat,
  Room,
} from '../bookings-api/booking';
import { BookingsApi } from '../bookings-api/bookings-api';
import { TimeOfDayPipe } from '../time-of-day-pipe/time-of-day-pipe';

interface DayBlock {
  readonly key: string;
  readonly start: string;
  readonly end: string;
  readonly booking: Booking | null;
}

interface RoomColumn {
  readonly room: Room;
  readonly blocks: readonly DayBlock[];
}

const pixelsPerMinute = 1;
const earliestHour = 8;
const latestHour = 22;
const slotMinutes = 30;
const newBookingMinutes = 60;
const lastMinuteOfDay = 23 * 60 + 59;

@Component({
  selector: 'app-day-view',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    FaIconComponent,
    Button,
    DatePicker,
    Message,
    BookingStatusTag,
    TimeOfDayPipe,
  ],
  templateUrl: './day-view.html',
  styleUrl: './day-view.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DayView implements OnInit {
  private readonly api = inject(BookingsApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly list = signal<BookingList | null>(null);
  private readonly lanes = viewChild.required<ElementRef<HTMLElement>>('lanes');
  private scrollingTo: number | null = null;

  readonly day = input<string>();

  protected readonly selectedDay = new FormControl(new Date(), { nonNullable: true });
  protected readonly rooms = signal<Room[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly pickerDateFormat = pickerDateFormat;
  protected readonly icons = {
    list: faList,
    reserved: faLock,
    previous: faChevronLeft,
    next: faChevronRight,
  };
  protected readonly lane = signal(0);
  protected readonly laneRoom = computed(() => this.rooms()[this.lane()]?.name ?? '');

  protected readonly columns = computed<RoomColumn[]>(() => {
    const list = this.list();
    return this.rooms().map((room) => ({
      room,
      blocks: [
        ...(list?.bookings ?? [])
          .filter((booking) => booking.roomId === room.id)
          .map((booking) => ({ key: booking.id, start: booking.start, end: booking.end, booking })),
        ...(list?.reservedSlots ?? [])
          .filter((slot) => slot.roomId === room.id)
          .map((slot, index) => ({
            key: `reserved-${index}`,
            start: slot.start,
            end: slot.end,
            booking: null,
          })),
      ].sort((a, b) => a.start.localeCompare(b.start)),
    }));
  });

  protected readonly isEmpty = computed(() =>
    this.columns().every((column) => column.blocks.length === 0),
  );

  protected readonly firstHour = computed(() =>
    Math.min(
      earliestHour,
      ...this.allBlocks().map((block) => Math.floor(minutesOf(block.start) / 60)),
    ),
  );

  protected readonly hours = computed(() => {
    const last = Math.max(
      latestHour,
      ...this.allBlocks().map((block) => Math.ceil(minutesOf(block.end) / 60)),
    );
    return Array.from({ length: last - this.firstHour() }, (_, index) => {
      const hour = this.firstHour() + index;
      return { hour, time: `${String(hour).padStart(2, '0')}:00` };
    });
  });

  protected readonly timelineHeight = computed(() => this.hours().length * 60 * pixelsPerMinute);

  ngOnInit(): void {
    const day = this.day();
    if (day) {
      this.selectedDay.setValue(dateOf(day), { emitEvent: false });
    }
    this.api.rooms().subscribe((rooms) => this.rooms.set(rooms));
    this.selectedDay.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      void this.router.navigate([], {
        queryParams: { day: isoDate(this.selectedDay.value) },
        replaceUrl: true,
      });
      this.load();
    });
    this.load();
  }

  protected topOf(block: DayBlock): number {
    return (minutesOf(block.start) - this.firstHour() * 60) * pixelsPerMinute;
  }

  protected heightOf(block: DayBlock): number {
    return (minutesOf(block.end) - minutesOf(block.start)) * pixelsPerMinute;
  }

  protected startBookingAtClick(room: Room, event: MouseEvent): void {
    if (event.target !== event.currentTarget) {
      return;
    }
    const timeline = event.currentTarget as HTMLElement;
    const offset = event.clientY - timeline.getBoundingClientRect().top;
    const clicked = this.firstHour() * 60 + Math.max(0, offset) / pixelsPerMinute;
    this.startBooking(room, Math.floor(clicked / slotMinutes) * slotMinutes);
  }

  protected startBookingAtDayStart(room: Room): void {
    this.startBooking(room, this.firstHour() * 60);
  }

  private startBooking(room: Room, start: number): void {
    const end = Math.min(start + newBookingMinutes, lastMinuteOfDay);
    void this.router.navigate(['/bookings/new'], {
      queryParams: {
        roomId: room.id,
        date: isoDate(this.selectedDay.value),
        start: timeText(start),
        end: timeText(end),
      },
    });
  }

  protected showLane(index: number): void {
    const lanes = this.lanes().nativeElement;
    const lane = Math.min(Math.max(index, 0), this.rooms().length - 1);
    this.scrollingTo = lane;
    lanes.scrollTo({ left: lane * lanes.clientWidth, behavior: 'smooth' });
    this.lane.set(lane);
  }

  protected followLaneScroll(): void {
    const lanes = this.lanes().nativeElement;
    if (lanes.clientWidth === 0) {
      return;
    }
    const lane = Math.round(lanes.scrollLeft / lanes.clientWidth);
    if (this.scrollingTo !== null) {
      if (lane !== this.scrollingTo) {
        return;
      }
      this.scrollingTo = null;
    }
    this.lane.set(lane);
  }

  private allBlocks(): DayBlock[] {
    return this.columns().flatMap((column) => column.blocks);
  }

  private load(): void {
    const day = isoDate(this.selectedDay.value);
    this.error.set(null);
    this.api.list({ ...noFilters, from: day, to: day }).subscribe({
      next: (list) => this.list.set(list),
      error: () => this.error.set('Could not load this day. Try again in a moment.'),
    });
  }
}

function timeText(minutes: number): string {
  return `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
}

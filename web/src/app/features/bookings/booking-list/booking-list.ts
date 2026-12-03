import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnInit,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  faCalendarDay,
  faLock,
  faPenToSquare,
  faPlus,
  faTrash,
} from '@fortawesome/free-solid-svg-icons';
import { ConfirmationService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { DatePicker } from 'primeng/datepicker';
import { Message } from 'primeng/message';
import { MultiSelect } from 'primeng/multiselect';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';

import {
  FieldErrors,
  fieldErrorsOf,
  problemDetailOf,
} from '../../../core/http/field-errors/field-errors';
import { BookingFilterStore } from '../booking-filter-store/booking-filter-store';
import { BookingStatusTag } from '../booking-status-tag/booking-status-tag';
import {
  Booking,
  BookingList as BookingListResult,
  bookingStatuses,
  BookingStatus,
  dateFormat,
  dateOf,
  isoDate,
  pickerDateFormat,
  Room,
} from '../bookings-api/booking';
import { BookingsApi } from '../bookings-api/bookings-api';
import { TimeOfDayPipe } from '../time-of-day-pipe/time-of-day-pipe';

interface SlotColumns {
  readonly key: string;
  readonly date: string;
  readonly start: string;
  readonly end: string;
  readonly roomName: string;
}

interface OwnRow extends SlotColumns {
  readonly kind: 'own';
  readonly booking: Booking;
}

interface ReservedRow extends SlotColumns {
  readonly kind: 'reserved';
}

type BookingRow = OwnRow | ReservedRow;

@Component({
  selector: 'app-booking-list',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    FaIconComponent,
    Button,
    ConfirmDialog,
    DatePicker,
    Message,
    MultiSelect,
    Select,
    TableModule,
    BookingStatusTag,
    TimeOfDayPipe,
  ],
  providers: [ConfirmationService],
  templateUrl: './booking-list.html',
  styleUrl: './booking-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingList implements OnInit {
  private readonly api = inject(BookingsApi);
  private readonly filterStore = inject(BookingFilterStore);
  private readonly confirmation = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly filterErrors = signal<FieldErrors>({});

  protected readonly statuses = [...bookingStatuses];
  protected readonly rooms = signal<Room[]>([]);
  protected readonly rows = signal<BookingRow[]>([]);
  protected readonly loading = signal(true);
  protected readonly rangeErrors = computed<readonly string[]>(
    () => this.filterErrors()['to'] ?? [],
  );
  protected readonly error = signal<string | null>(null);
  protected readonly dateFormat = dateFormat;
  protected readonly pickerDateFormat = pickerDateFormat;
  protected readonly icons = {
    add: faPlus,
    day: faCalendarDay,
    edit: faPenToSquare,
    delete: faTrash,
    reserved: faLock,
  };

  protected readonly filters = new FormGroup({
    status: new FormControl<BookingStatus[]>([], { nonNullable: true }),
    roomId: new FormControl<string | null>(null),
    from: new FormControl<Date | null>(null),
    to: new FormControl<Date | null>(null),
  });

  ngOnInit(): void {
    const current = this.filterStore.filters();
    this.filters.setValue(
      {
        status: [...current.status],
        roomId: current.roomId,
        from: current.from ? dateOf(current.from) : null,
        to: current.to ? dateOf(current.to) : null,
      },
      { emitEvent: false },
    );
    this.api.rooms().subscribe((rooms) => this.rooms.set(rooms));
    this.filters.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
      const value = this.filters.getRawValue();
      this.filterStore.filters.set({
        status: value.status,
        roomId: value.roomId,
        from: value.from ? isoDate(value.from) : null,
        to: value.to ? isoDate(value.to) : null,
      });
      this.load();
    });
    this.load();
  }

  protected confirmDelete(booking: Booking): void {
    this.confirmation.confirm({
      header: 'Delete booking',
      message: `Delete "${booking.eventName}"? This cannot be undone.`,
      acceptLabel: 'Delete',
      rejectLabel: 'Keep',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.api.delete(booking.id).subscribe({
          next: () => this.load(),
          error: (error: unknown) =>
            this.error.set(problemDetailOf(error) ?? 'Could not delete the booking.'),
        }),
    });
  }

  private load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.filterErrors.set({});
    this.api.list(this.filterStore.filters()).subscribe({
      next: (list) => {
        this.rows.set(rowsOf(list));
        this.loading.set(false);
      },
      error: (error: unknown) => {
        const fieldErrors = fieldErrorsOf(error);
        this.filterErrors.set(fieldErrors);
        if (Object.keys(fieldErrors).length === 0) {
          this.error.set('Could not load the bookings. Try again in a moment.');
        }
        this.rows.set([]);
        this.loading.set(false);
      },
    });
  }
}

function rowsOf(list: BookingListResult): BookingRow[] {
  const own: BookingRow[] = list.bookings.map((booking) => ({
    kind: 'own',
    key: booking.id,
    booking,
    date: booking.date,
    start: booking.start,
    end: booking.end,
    roomName: booking.roomName,
  }));
  const reserved: BookingRow[] = list.reservedSlots.map((slot, index) => ({
    kind: 'reserved',
    key: `reserved-${index}`,
    date: slot.date,
    start: slot.start,
    end: slot.end,
    roomName: slot.roomName,
  }));
  return [...own, ...reserved].sort(
    (a, b) => a.date.localeCompare(b.date) || a.start.localeCompare(b.start),
  );
}

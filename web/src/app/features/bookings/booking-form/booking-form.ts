import { DatePipe, formatDate } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  LOCALE_ID,
  OnInit,
  signal,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faArrowLeft, faFloppyDisk, faTrash } from '@fortawesome/free-solid-svg-icons';
import { ConfirmationService } from 'primeng/api';
import { Button } from 'primeng/button';
import { ConfirmDialog } from 'primeng/confirmdialog';
import { DatePicker } from 'primeng/datepicker';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { Textarea } from 'primeng/textarea';

import { FormSubmission } from '../../../core/http/form-submission/form-submission';
import { BookingStatusTag } from '../booking-status-tag/booking-status-tag';
import {
  Booking,
  BookingStatus,
  dateFormat,
  dateOf,
  isoDate,
  pickerDateFormat,
  Room,
  shortTime,
  timeOf,
} from '../bookings-api/booking';
import { BookingsApi } from '../bookings-api/bookings-api';
import { TimeOfDayPipe } from '../time-of-day-pipe/time-of-day-pipe';

const quarterHours = Array.from(
  { length: 96 },
  (_, index) =>
    `${String(Math.floor(index / 4)).padStart(2, '0')}:${String((index % 4) * 15).padStart(2, '0')}`,
);
const lastMinute = '23:59';

const statusActions: Readonly<Record<BookingStatus, string>> = {
  Lead: 'Lead',
  Tentative: 'Hold (tentative)',
  Confirmed: 'Confirm',
  Completed: 'Mark completed',
  Cancelled: 'Cancel booking',
};

@Component({
  selector: 'app-booking-form',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    FaIconComponent,
    Button,
    ConfirmDialog,
    DatePicker,
    InputNumber,
    InputText,
    Message,
    Select,
    Textarea,
    BookingStatusTag,
    TimeOfDayPipe,
  ],
  providers: [ConfirmationService],
  templateUrl: './booking-form.html',
  styleUrl: './booking-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingForm implements OnInit {
  private readonly api = inject(BookingsApi);
  private readonly router = inject(Router);
  private readonly confirmation = inject(ConfirmationService);
  private readonly locale = inject(LOCALE_ID);

  readonly id = input<string>();
  readonly roomId = input<string>();
  readonly date = input<string>();
  readonly start = input<string>();
  readonly end = input<string>();

  protected readonly rooms = signal<Room[]>([]);
  protected readonly timeOptions = computed(() => {
    const booking = this.booking();
    const times = new Set([...quarterHours, lastMinute]);
    if (booking) {
      times.add(shortTime(booking.start));
      times.add(shortTime(booking.end));
    }
    for (const time of [this.start(), this.end()]) {
      if (time) {
        times.add(shortTime(time));
      }
    }
    return [...times]
      .sort()
      .map((time) => ({ value: time, label: formatDate(timeOf(time), 'h:mm a', this.locale) }));
  });
  protected readonly roomOptions = computed(() =>
    this.rooms().map((room) => ({
      id: room.id,
      label: `${room.name} (up to ${room.capacity})`,
    })),
  );
  protected readonly booking = signal<Booking | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly readOnly = computed(() => this.booking()?.nextStatuses.length === 0);
  protected readonly actions = computed(() =>
    (this.booking()?.nextStatuses ?? []).map((status) => ({
      status,
      label: statusActions[status],
    })),
  );
  protected readonly dateFormat = dateFormat;
  protected readonly pickerDateFormat = pickerDateFormat;
  protected readonly icons = { back: faArrowLeft, save: faFloppyDisk, delete: faTrash };

  protected readonly form = new FormGroup({
    eventName: new FormControl('', { nonNullable: true }),
    clientName: new FormControl('', { nonNullable: true }),
    clientEmail: new FormControl('', { nonNullable: true }),
    roomId: new FormControl<string | null>(null),
    date: new FormControl<Date | null>(null),
    start: new FormControl<string | null>(null),
    end: new FormControl<string | null>(null),
    guests: new FormControl<number | null>(null),
    notes: new FormControl('', { nonNullable: true }),
  });
  protected readonly submission = new FormSubmission(
    'Could not save the booking. Try again in a moment.',
    this.form,
  );
  protected readonly statusChange = new FormSubmission(
    'Could not change the status. Try again in a moment.',
  );

  ngOnInit(): void {
    this.api.rooms().subscribe((rooms) => this.rooms.set(rooms));
    const id = this.id();
    if (id) {
      this.api.get(id).subscribe({
        next: (booking) => this.show(booking),
        error: () => this.loadError.set('This booking does not exist or is not yours.'),
      });
      return;
    }
    this.prefillFromDayView();
  }

  protected save(): void {
    const value = this.form.getRawValue();
    const request = {
      eventName: value.eventName,
      clientName: value.clientName,
      clientEmail: value.clientEmail || null,
      roomId: value.roomId,
      date: value.date ? isoDate(value.date) : null,
      start: value.start,
      end: value.end,
      guests: value.guests,
      notes: value.notes || null,
    };
    const booking = this.booking();
    const saving = booking ? this.api.update(booking.id, request) : this.api.create(request);
    this.submission.send(saving, () => void this.router.navigateByUrl('/bookings'));
  }

  protected changeStatus(status: BookingStatus): void {
    const booking = this.booking()!;
    const send = (): void =>
      this.statusChange.send(this.api.changeStatus(booking.id, status), (changed) => {
        this.statusChange.submitting.set(false);
        this.show(changed);
      });
    if (status === 'Cancelled') {
      this.confirmation.confirm({
        header: 'Cancel booking',
        message: `Cancel "${booking.eventName}"? A cancelled booking can no longer be changed.`,
        acceptLabel: 'Cancel booking',
        rejectLabel: 'Keep it',
        acceptButtonProps: { severity: 'danger' },
        rejectButtonProps: { severity: 'secondary', outlined: true },
        accept: send,
      });
    } else {
      send();
    }
  }

  protected confirmDelete(): void {
    const booking = this.booking()!;
    this.confirmation.confirm({
      header: 'Delete booking',
      message: `Delete "${booking.eventName}"? This cannot be undone.`,
      acceptLabel: 'Delete',
      rejectLabel: 'Keep',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.statusChange.send(
          this.api.delete(booking.id),
          () => void this.router.navigateByUrl('/bookings'),
        ),
    });
  }

  private prefillFromDayView(): void {
    const date = this.date();
    const start = this.start();
    const end = this.end();
    this.form.patchValue({
      roomId: this.roomId() ?? null,
      date: date ? dateOf(date) : null,
      start: start ? shortTime(start) : null,
      end: end ? shortTime(end) : null,
    });
  }

  private show(booking: Booking): void {
    this.booking.set(booking);
    this.form.setValue({
      eventName: booking.eventName,
      clientName: booking.clientName,
      clientEmail: booking.clientEmail ?? '',
      roomId: booking.roomId,
      date: dateOf(booking.date),
      start: shortTime(booking.start),
      end: shortTime(booking.end),
      guests: booking.guests,
      notes: booking.notes ?? '',
    });
    if (booking.nextStatuses.length === 0) {
      this.form.disable();
    }
  }
}

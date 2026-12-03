import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Tag } from 'primeng/tag';

import { BookingStatus } from '../bookings-api/booking';

type Severity = 'secondary' | 'warn' | 'success' | 'info' | 'danger';

const severities: Readonly<Record<BookingStatus, Severity>> = {
  Lead: 'secondary',
  Tentative: 'warn',
  Confirmed: 'success',
  Completed: 'info',
  Cancelled: 'danger',
};

@Component({
  selector: 'app-booking-status-tag',
  imports: [Tag],
  template: `<p-tag [value]="status()" [severity]="severity()" data-testid="status" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingStatusTag {
  readonly status = input.required<BookingStatus>();

  protected readonly severity = computed(() => severities[this.status()]);
}

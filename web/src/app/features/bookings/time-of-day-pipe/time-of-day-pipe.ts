import { formatDate } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';

import { timeOf } from '../bookings-api/booking';

@Pipe({ name: 'timeOfDay' })
export class TimeOfDayPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(isoTime: string): string {
    return formatDate(timeOf(isoTime), 'h:mm a', this.locale);
  }
}

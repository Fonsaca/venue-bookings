import { Injectable, signal } from '@angular/core';

import { BookingFilters } from '../bookings-api/booking';

export const noFilters: BookingFilters = { status: [], roomId: null, from: null, to: null };

@Injectable({ providedIn: 'root' })
export class BookingFilterStore {
  readonly filters = signal<BookingFilters>(noFilters);
}

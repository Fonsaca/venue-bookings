import { Routes } from '@angular/router';

import { BookingForm } from './booking-form/booking-form';
import { BookingList } from './booking-list/booking-list';
import { DayView } from './day-view/day-view';

export const bookingsRoutes: Routes = [
  { path: '', component: BookingList, title: 'Bookings · Venue Bookings' },
  { path: 'day', component: DayView, title: 'Day view · Venue Bookings' },
  { path: 'new', component: BookingForm, title: 'New booking · Venue Bookings' },
  { path: ':id', component: BookingForm, title: 'Booking · Venue Bookings' },
];

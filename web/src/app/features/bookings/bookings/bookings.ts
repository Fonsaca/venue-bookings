import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faCalendarDays } from '@fortawesome/free-solid-svg-icons';

import { SessionStore } from '../../../core/auth/session/session-store';

@Component({
  selector: 'app-bookings',
  imports: [FaIconComponent],
  templateUrl: './bookings.html',
  styleUrl: './bookings.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Bookings {
  protected readonly currentUser = inject(SessionStore).currentUser;
  protected readonly calendarIcon = faCalendarDays;
}

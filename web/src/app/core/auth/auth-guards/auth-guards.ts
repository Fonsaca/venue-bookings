import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router } from '@angular/router';

import { SessionStore } from '../session/session-store';

export const loggedInGuard: CanMatchFn = () =>
  inject(SessionStore).isActive() || inject(Router).createUrlTree(['/login']);

export const guestGuard: CanActivateFn = () =>
  !inject(SessionStore).isActive() || inject(Router).createUrlTree(['/bookings']);

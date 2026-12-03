import { Routes } from '@angular/router';

import { loggedInGuard } from './core/auth/auth-guards/auth-guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'bookings' },
  {
    path: 'bookings',
    canMatch: [loggedInGuard],
    loadChildren: () => import('./features/bookings/bookings.routes').then((m) => m.bookingsRoutes),
  },
  {
    path: '',
    loadChildren: () => import('./features/auth/auth.routes').then((m) => m.authRoutes),
  },
  { path: '**', redirectTo: 'bookings' },
];

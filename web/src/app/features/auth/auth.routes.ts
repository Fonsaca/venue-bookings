import { Routes } from '@angular/router';

import { guestGuard } from '../../core/auth/auth-guards/auth-guards';
import { Login } from './login/login';
import { Register } from './register/register';

export const authRoutes: Routes = [
  { path: 'login', component: Login, canActivate: [guestGuard], title: 'Log in · Venue Bookings' },
  {
    path: 'register',
    component: Register,
    canActivate: [guestGuard],
    title: 'Create account · Venue Bookings',
  },
];

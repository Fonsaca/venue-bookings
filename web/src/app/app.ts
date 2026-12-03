import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  faCalendarCheck,
  faCalendarDay,
  faList,
  faRightFromBracket,
} from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';

import { SessionStore } from './core/auth/session/session-store';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, FaIconComponent, Button],
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly sessionStore = inject(SessionStore);

  protected readonly logo = faCalendarCheck;
  protected readonly logOutIcon = faRightFromBracket;
  protected readonly bookingsIcon = faList;
  protected readonly dayViewIcon = faCalendarDay;
  protected readonly currentUser = this.sessionStore.currentUser;

  protected logOut(): void {
    this.sessionStore.end();
  }
}

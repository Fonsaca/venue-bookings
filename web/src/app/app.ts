import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faCalendarCheck, faRightFromBracket } from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';

import { SessionStore } from './core/auth/session/session-store';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, FaIconComponent, Button],
  templateUrl: './app.html',
  styleUrl: './app.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class App {
  private readonly sessionStore = inject(SessionStore);

  protected readonly logo = faCalendarCheck;
  protected readonly logOutIcon = faRightFromBracket;
  protected readonly currentUser = this.sessionStore.currentUser;

  protected logOut(): void {
    this.sessionStore.end();
  }
}

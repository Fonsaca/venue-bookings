import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faRightToBracket } from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';
import { Card } from 'primeng/card';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';

import { IdentityApi } from '../../../core/auth/identity-api/identity-api';
import { SessionStore } from '../../../core/auth/session/session-store';
import { FormSubmission } from '../../../core/http/form-submission/form-submission';

@Component({
  selector: 'app-login',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    FaIconComponent,
    Button,
    Card,
    InputText,
    Message,
    Password,
  ],
  templateUrl: './login.html',
  styleUrl: '../auth-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Login {
  private readonly identityApi = inject(IdentityApi);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true }),
    password: new FormControl('', { nonNullable: true }),
  });
  protected readonly submission = new FormSubmission(
    'Could not log in right now. Try again in a moment.',
    this.form,
  );
  protected readonly logInIcon = faRightToBracket;

  protected submit(): void {
    this.submission.send(this.identityApi.logIn(this.form.getRawValue()), (session) => {
      this.sessionStore.start(session);
      void this.router.navigateByUrl('/bookings');
    });
  }
}

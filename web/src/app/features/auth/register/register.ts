import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import { faUserPlus } from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';
import { Card } from 'primeng/card';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Password } from 'primeng/password';

import { IdentityApi } from '../../../core/auth/identity-api/identity-api';
import { SessionStore } from '../../../core/auth/session/session-store';
import { FormSubmission } from '../../../core/http/form-submission/form-submission';

@Component({
  selector: 'app-register',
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
  templateUrl: './register.html',
  styleUrl: '../auth-page.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Register {
  private readonly identityApi = inject(IdentityApi);
  private readonly sessionStore = inject(SessionStore);
  private readonly router = inject(Router);

  protected readonly form = new FormGroup({
    name: new FormControl('', { nonNullable: true }),
    email: new FormControl('', { nonNullable: true }),
    password: new FormControl('', { nonNullable: true }),
  });
  protected readonly submission = new FormSubmission(
    'Could not create the account right now. Try again in a moment.',
    this.form,
  );
  protected readonly registerIcon = faUserPlus;

  protected submit(): void {
    this.submission.send(this.identityApi.register(this.form.getRawValue()), (session) => {
      this.sessionStore.start(session);
      void this.router.navigateByUrl('/bookings');
    });
  }
}

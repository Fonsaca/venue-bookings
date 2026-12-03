import { signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { Observable } from 'rxjs';

import { FieldErrors, fieldErrorsOf, problemDetailOf } from '../field-errors/field-errors';

export class FormSubmission {
  private readonly fieldErrors = signal<FieldErrors>({});

  readonly formError = signal<string | null>(null);
  readonly submitting = signal(false);

  constructor(
    private readonly unexpectedError: string,
    form?: FormGroup,
  ) {
    for (const [field, control] of Object.entries(form?.controls ?? {})) {
      control.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.clearErrorsOf(field));
    }
  }

  errorsFor(field: string): readonly string[] {
    return this.fieldErrors()[field] ?? [];
  }

  send<T>(request: Observable<T>, succeeded: (response: T) => void): void {
    this.submitting.set(true);
    this.fieldErrors.set({});
    this.formError.set(null);

    request.subscribe({
      next: succeeded,
      error: (error: unknown) => {
        this.submitting.set(false);
        const fieldErrors = fieldErrorsOf(error);
        this.fieldErrors.set(fieldErrors);
        if (Object.keys(fieldErrors).length === 0) {
          this.formError.set(problemDetailOf(error) ?? this.unexpectedError);
        }
      },
    });
  }

  private clearErrorsOf(field: string): void {
    this.formError.set(null);
    const { [field]: cleared, ...remaining } = this.fieldErrors();
    if (cleared) {
      this.fieldErrors.set(remaining);
    }
  }
}

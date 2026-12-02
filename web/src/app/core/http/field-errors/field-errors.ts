import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';

export type FieldErrors = Readonly<Record<string, readonly string[]>>;

interface ValidationProblem {
  readonly errors?: FieldErrors;
}

interface Problem {
  readonly detail?: string;
}

export function fieldErrorsOf(error: unknown): FieldErrors {
  if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.BadRequest) {
    return (error.error as ValidationProblem | null)?.errors ?? {};
  }
  return {};
}

export function problemDetailOf(error: unknown): string | null {
  if (error instanceof HttpErrorResponse) {
    return (error.error as Problem | null)?.detail ?? null;
  }
  return null;
}

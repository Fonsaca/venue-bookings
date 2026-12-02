import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FaIconComponent } from '@fortawesome/angular-fontawesome';
import {
  faCircleCheck,
  faCircleXmark,
  faRotateRight,
  faServer,
  faSpinner,
} from '@fortawesome/free-solid-svg-icons';
import { Button } from 'primeng/button';
import { Card } from 'primeng/card';
import { Tag } from 'primeng/tag';

import { ApiName, ApiStatus } from './api/api-health';
import { HealthApi } from './api/health-api';

interface ApiCard {
  readonly name: ApiName;
  readonly title: string;
  readonly purpose: string;
}

@Component({
  selector: 'app-health-status',
  imports: [Button, Card, Tag, FaIconComponent],
  templateUrl: './health-status.html',
  styleUrl: './health-status.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HealthStatus {
  private readonly healthApi = inject(HealthApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly apis: readonly ApiCard[] = [
    { name: 'identity', title: 'Identity API', purpose: 'Coordinator accounts and sign-in' },
    { name: 'bookings', title: 'Bookings API', purpose: 'Rooms and event bookings' },
  ];
  protected readonly statuses = signal<Partial<Record<ApiName, ApiStatus>>>({});
  protected readonly icons = {
    server: faServer,
    up: faCircleCheck,
    down: faCircleXmark,
    checking: faSpinner,
    refresh: faRotateRight,
  };

  constructor() {
    this.refresh();
  }

  protected refresh(): void {
    this.statuses.set({});
    for (const api of this.apis) {
      this.healthApi
        .check(api.name)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe((health) =>
          this.statuses.update((current) => ({ ...current, [health.api]: health.status })),
        );
    }
  }
}

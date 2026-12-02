import { ChangeDetectionStrategy, Component } from '@angular/core';

import { HealthStatus } from '../../health/health-status/health-status';

@Component({
  selector: 'app-home',
  imports: [HealthStatus],
  templateUrl: './home.html',
  styleUrl: './home.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home {}

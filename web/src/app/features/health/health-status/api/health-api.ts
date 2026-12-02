import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, map, Observable, of } from 'rxjs';

import { ApiHealth, ApiName } from './api-health';
import { HealthResponse } from './health-response';

@Injectable({ providedIn: 'root' })
export class HealthApi {
  private readonly http = inject(HttpClient);

  check(api: ApiName): Observable<ApiHealth> {
    return this.http.get<HealthResponse>(`/api/${api}/health`).pipe(
      map((response): ApiHealth => ({
        api,
        status: response.status === 'Healthy' ? 'up' : 'down',
      })),
      catchError(() => of<ApiHealth>({ api, status: 'down' })),
    );
  }
}

import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { ApiHealth } from './api-health';
import { HealthApi } from './health-api';

describe('HealthApi', () => {
  let healthApi: HealthApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    healthApi = TestBed.inject(HealthApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function checkIdentity(): ApiHealth[] {
    const results: ApiHealth[] = [];
    healthApi.check('identity').subscribe((health) => results.push(health));
    return results;
  }

  it('reports an API as up when it answers Healthy', () => {
    const results = checkIdentity();

    http.expectOne('/api/identity/health').flush({ service: 'identity', status: 'Healthy' });

    expect(results).toEqual([{ api: 'identity', status: 'up' }]);
  });

  it('reports an API as down when it answers another status', () => {
    const results = checkIdentity();

    http.expectOne('/api/identity/health').flush({ service: 'identity', status: 'Degraded' });

    expect(results).toEqual([{ api: 'identity', status: 'down' }]);
  });

  it('reports an API as down when the call fails', () => {
    const results = checkIdentity();

    http
      .expectOne('/api/identity/health')
      .flush('Bad Gateway', { status: 502, statusText: 'Bad Gateway' });

    expect(results).toEqual([{ api: 'identity', status: 'down' }]);
  });
});

import { TestBed } from '@angular/core/testing';
import { Observable, of, Subject } from 'rxjs';

import { ApiHealth, ApiName, ApiStatus } from './api/api-health';
import { HealthApi } from './api/health-api';
import { HealthStatus } from './health-status';

class FakeHealthApi {
  readonly answers = new Map<ApiName, Observable<ApiHealth>>();

  answer(api: ApiName, status: ApiStatus): void {
    this.answers.set(api, of({ api, status }));
  }

  check(api: ApiName): Observable<ApiHealth> {
    return this.answers.get(api) ?? new Subject<ApiHealth>();
  }
}

describe('HealthStatus', () => {
  let fakeHealthApi: FakeHealthApi;

  beforeEach(() => {
    fakeHealthApi = new FakeHealthApi();
    TestBed.configureTestingModule({
      imports: [HealthStatus],
      providers: [{ provide: HealthApi, useValue: fakeHealthApi }],
    });
  });

  async function render(): Promise<HTMLElement> {
    const fixture = TestBed.createComponent(HealthStatus);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  function statusOf(page: HTMLElement, api: ApiName): string | undefined {
    return page.querySelector(`[data-api="${api}"] p-tag`)?.textContent?.trim();
  }

  it('shows each API with its own status', async () => {
    fakeHealthApi.answer('identity', 'up');
    fakeHealthApi.answer('bookings', 'down');

    const page = await render();

    expect(statusOf(page, 'identity')).toBe('Up');
    expect(statusOf(page, 'bookings')).toBe('Down');
  });

  it('shows Checking while an API has not answered yet', async () => {
    fakeHealthApi.answer('identity', 'up');

    const page = await render();

    expect(statusOf(page, 'identity')).toBe('Up');
    expect(statusOf(page, 'bookings')).toBe('Checking');
  });
});

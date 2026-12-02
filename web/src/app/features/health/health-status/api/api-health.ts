export type ApiName = 'identity' | 'bookings';

export type ApiStatus = 'up' | 'down';

export interface ApiHealth {
  readonly api: ApiName;
  readonly status: ApiStatus;
}

import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import {
  Booking,
  BookingFilters,
  BookingList,
  BookingStatus,
  Room,
  SaveBookingRequest,
} from './booking';

@Injectable({ providedIn: 'root' })
export class BookingsApi {
  private readonly http = inject(HttpClient);

  rooms(): Observable<Room[]> {
    return this.http.get<Room[]>('/api/rooms');
  }

  list(filters: BookingFilters): Observable<BookingList> {
    let params = new HttpParams();
    for (const status of filters.status) {
      params = params.append('status', status);
    }
    if (filters.roomId) {
      params = params.set('roomId', filters.roomId);
    }
    if (filters.from) {
      params = params.set('from', filters.from);
    }
    if (filters.to) {
      params = params.set('to', filters.to);
    }
    return this.http.get<BookingList>('/api/bookings', { params });
  }

  get(id: string): Observable<Booking> {
    return this.http.get<Booking>(`/api/bookings/${id}`);
  }

  create(request: SaveBookingRequest): Observable<Booking> {
    return this.http.post<Booking>('/api/bookings', withSeconds(request));
  }

  update(id: string, request: SaveBookingRequest): Observable<Booking> {
    return this.http.put<Booking>(`/api/bookings/${id}`, withSeconds(request));
  }

  changeStatus(id: string, status: BookingStatus): Observable<Booking> {
    return this.http.put<Booking>(`/api/bookings/${id}/status`, { status });
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/bookings/${id}`);
  }
}

function withSeconds(request: SaveBookingRequest): SaveBookingRequest {
  return { ...request, start: timeOf(request.start), end: timeOf(request.end) };
}

function timeOf(time: string | null): string | null {
  return time && /^\d{2}:\d{2}$/.test(time) ? `${time}:00` : time || null;
}

export type BookingStatus = 'Lead' | 'Tentative' | 'Confirmed' | 'Completed' | 'Cancelled';

export const bookingStatuses: readonly BookingStatus[] = [
  'Lead',
  'Tentative',
  'Confirmed',
  'Completed',
  'Cancelled',
];

export interface Room {
  readonly id: string;
  readonly name: string;
  readonly capacity: number;
}

export interface Booking {
  readonly id: string;
  readonly eventName: string;
  readonly clientName: string;
  readonly clientEmail: string | null;
  readonly roomId: string;
  readonly roomName: string;
  readonly date: string;
  readonly start: string;
  readonly end: string;
  readonly guests: number;
  readonly notes: string | null;
  readonly status: BookingStatus;
  readonly nextStatuses: readonly BookingStatus[];
  readonly canBeDeleted: boolean;
  readonly createdAt: string;
}

export interface ReservedSlot {
  readonly roomId: string;
  readonly roomName: string;
  readonly date: string;
  readonly start: string;
  readonly end: string;
}

export interface BookingList {
  readonly bookings: readonly Booking[];
  readonly reservedSlots: readonly ReservedSlot[];
}

export interface BookingFilters {
  readonly status: readonly BookingStatus[];
  readonly roomId: string | null;
  readonly from: string | null;
  readonly to: string | null;
}

export interface SaveBookingRequest {
  readonly eventName: string;
  readonly clientName: string;
  readonly clientEmail: string | null;
  readonly roomId: string | null;
  readonly date: string | null;
  readonly start: string | null;
  readonly end: string | null;
  readonly guests: number | null;
  readonly notes: string | null;
}

export const dateFormat = 'MMM, dd yyyy';
export const pickerDateFormat = 'M, dd yy';

export function isoDate(date: Date): string {
  return `${date.getFullYear()}-${twoDigits(date.getMonth() + 1)}-${twoDigits(date.getDate())}`;
}

export function shortTime(isoTimeText: string): string {
  return isoTimeText.slice(0, 5);
}

export function dateOf(isoDateText: string): Date {
  const [year, month, day] = isoDateText.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function timeOf(isoTimeText: string): Date {
  const [hours, minutes] = isoTimeText.split(':').map(Number);
  return new Date(2000, 0, 1, hours, minutes);
}

export function minutesOf(isoTimeText: string): number {
  const [hours, minutes] = isoTimeText.split(':').map(Number);
  return hours * 60 + minutes;
}

function twoDigits(value: number): string {
  return String(value).padStart(2, '0');
}

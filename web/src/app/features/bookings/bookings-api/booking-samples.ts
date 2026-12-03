import { Booking, Room } from './booking';

export const sampleRooms: Room[] = [
  { id: 'boardroom', name: 'Boardroom', capacity: 20 },
  { id: 'main-hall', name: 'Main Hall', capacity: 200 },
];

export function sampleBooking(changes: Partial<Booking> = {}): Booking {
  return {
    id: 'booking-1',
    eventName: 'Harper wedding',
    clientName: 'Olivia Harper',
    clientEmail: 'olivia.harper@example.com',
    roomId: 'main-hall',
    roomName: 'Main Hall',
    date: '2026-03-14',
    start: '10:00:00',
    end: '14:00:00',
    guests: 120,
    notes: null,
    status: 'Lead',
    nextStatuses: ['Tentative', 'Confirmed', 'Completed', 'Cancelled'],
    canBeDeleted: true,
    createdAt: '2026-03-01T14:00:00Z',
    ...changes,
  };
}

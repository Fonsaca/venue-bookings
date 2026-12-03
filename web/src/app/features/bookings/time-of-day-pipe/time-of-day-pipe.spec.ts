import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { TimeOfDayPipe } from './time-of-day-pipe';

describe('TimeOfDayPipe', () => {
  function format(time: string): string {
    TestBed.configureTestingModule({ providers: [{ provide: LOCALE_ID, useValue: 'en-US' }] });
    return TestBed.runInInjectionContext(() => new TimeOfDayPipe()).transform(time);
  }

  it('shows morning times with AM', () => expect(format('09:05:00')).toBe('9:05 AM'));

  it('shows afternoon times with PM', () => expect(format('14:30:00')).toBe('2:30 PM'));

  it('shows noon and midnight as 12', () => {
    expect(format('12:00')).toBe('12:00 PM');
    TestBed.resetTestingModule();
    expect(format('00:00')).toBe('12:00 AM');
  });
});

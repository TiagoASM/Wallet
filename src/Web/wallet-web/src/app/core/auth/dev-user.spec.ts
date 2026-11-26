import { TestBed } from '@angular/core/testing';
import { DevUser } from './dev-user';

describe('DevUser', () => {
  beforeEach(() => localStorage.clear());

  it('defaults to alice', () => {
    expect(TestBed.inject(DevUser).userId()).toBe('alice');
  });

  it('remembers the chosen user across reloads', () => {
    TestBed.inject(DevUser).set('  Tiago ');

    TestBed.resetTestingModule();

    expect(TestBed.inject(DevUser).userId()).toBe('Tiago');
  });
});

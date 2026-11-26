import { TestBed } from '@angular/core/testing';
import { DevUser } from './dev-user';
import { DevUserSwitcher } from './dev-user-switcher';

describe('DevUserSwitcher', () => {
  beforeEach(() => localStorage.clear());

  it('switches the dev user when a new name is committed', async () => {
    const fixture = TestBed.createComponent(DevUserSwitcher);
    await fixture.whenStable();
    const field = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    expect(field.value).toBe('alice');

    field.value = 'Tiago';
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new Event('blur'));

    expect(TestBed.inject(DevUser).userId()).toBe('Tiago');
  });
});

import { TestBed } from '@angular/core/testing';
import { ToastOutlet } from './toast-outlet';
import { Toasts } from './toasts';

describe('ToastOutlet', () => {
  it('shows the open toasts and removes one when it is dismissed', async () => {
    const fixture = TestBed.createComponent(ToastOutlet);
    const toasts = TestBed.inject(Toasts);
    const element = fixture.nativeElement as HTMLElement;

    toasts.show('First');
    toasts.error('Second');
    await fixture.whenStable();
    expect(Array.from(element.querySelectorAll('.toast__message')).map((node) => node.textContent)).toEqual([
      'First',
      'Second',
    ]);

    (element.querySelector('wl-toast button') as HTMLButtonElement).click();
    await fixture.whenStable();
    expect(Array.from(element.querySelectorAll('.toast__message')).map((node) => node.textContent)).toEqual([
      'Second',
    ]);
  });
});

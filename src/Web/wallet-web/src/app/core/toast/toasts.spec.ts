import { TestBed } from '@angular/core/testing';
import { Toasts, toastDurationMs } from './toasts';

describe('Toasts', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('adds toasts and dismisses them by id', () => {
    const toasts = TestBed.inject(Toasts);

    toasts.show('Saved', 'success');
    toasts.error('Failed');
    expect(toasts.all().map((toast) => [toast.message, toast.variant])).toEqual([
      ['Saved', 'success'],
      ['Failed', 'danger'],
    ]);

    toasts.dismiss(toasts.all()[0].id);
    expect(toasts.all().map((toast) => toast.message)).toEqual(['Failed']);
  });

  it('closes a toast by itself after a while', () => {
    const toasts = TestBed.inject(Toasts);

    toasts.show('Saved');
    vi.advanceTimersByTime(toastDurationMs - 1);
    expect(toasts.all().length).toBe(1);

    vi.advanceTimersByTime(1);
    expect(toasts.all().length).toBe(0);
  });
});

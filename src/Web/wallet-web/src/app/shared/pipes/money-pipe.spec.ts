import { TestBed } from '@angular/core/testing';
import { MoneyPipe } from './money-pipe';

describe('MoneyPipe', () => {
  const pipe = () => TestBed.runInInjectionContext(() => new MoneyPipe());

  it('formats with the currency symbol and two decimals', () => {
    expect(pipe().transform(250, 'EUR')).toBe('€250.00');
    expect(pipe().transform(1234.5, 'USD')).toBe('$1,234.50');
  });

  it('rounds extra decimals for display only', () => {
    expect(pipe().transform(10.1251, 'EUR')).toBe('€10.13');
  });

  it('keeps the sign of negative amounts', () => {
    expect(pipe().transform(-301, 'EUR')).toBe('-€301.00');
  });

  it('returns an empty string when there is no amount', () => {
    expect(pipe().transform(null, 'EUR')).toBe('');
    expect(pipe().transform(undefined, 'EUR')).toBe('');
  });
});

import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import { moneyAmount } from './money-validators';

describe('moneyAmount', () => {
  function errorsFor(amount: number | null) {
    const amountForm = TestBed.runInInjectionContext(() =>
      form(signal({ amount }), (path) => moneyAmount(path.amount)),
    );
    return amountForm.amount().errors().map((error) => error.message);
  }

  it.each([250, 12.5, 0.0001, 1.1234, 999999.9999])('accepts %s', (amount) => {
    expect(errorsFor(amount)).toEqual([]);
  });

  it('rejects an empty field', () => {
    expect(errorsFor(null)).toEqual(['Enter an amount']);
  });

  it('rejects text that is not a number with its own message', () => {
    expect(errorsFor(Number.NaN)).toEqual(['Enter a valid amount']);
  });

  it.each([0, -5])('rejects %s as not greater than zero', (amount) => {
    expect(errorsFor(amount)).toEqual(['Must be greater than zero']);
  });

  it.each([10.12345, 0.00001])('rejects %s for having more than 4 decimal places', (amount) => {
    expect(errorsFor(amount)).toEqual(['At most 4 decimal places']);
  });
});

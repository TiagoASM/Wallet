import { TestBed } from '@angular/core/testing';
import { MoneyInput } from './money-input';

describe('MoneyInput', () => {
  async function render(inputs: Record<string, unknown> = {}) {
    const fixture = TestBed.createComponent(MoneyInput);
    fixture.componentRef.setInput('label', 'Amount');
    for (const [name, value] of Object.entries(inputs)) {
      fixture.componentRef.setInput(name, value);
    }
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const field = element.querySelector('input') as HTMLInputElement;
    return { fixture, element, field };
  }

  async function type(fixture: { whenStable(): Promise<unknown> }, field: HTMLInputElement, text: string) {
    field.value = text;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  it('shows the label, the currency symbol and the initial value', async () => {
    const { element, field } = await render({ value: 250 });

    expect(element.querySelector('.money-input__label')?.textContent).toBe('Amount');
    expect(element.querySelector('.money-input__currency')?.textContent).toBe('€');
    expect(field.value).toBe('250');
  });

  it('turns typed text into a number, accepting a comma as decimal separator', async () => {
    const { fixture, field } = await render();

    await type(fixture, field, '12,50');

    expect(fixture.componentInstance.value()).toBe(12.5);
    expect(field.value).toBe('12,50');
  });

  it('keeps the text while typing a decimal point', async () => {
    const { fixture, field } = await render();

    await type(fixture, field, '12.');

    expect(fixture.componentInstance.value()).toBe(12);
    expect(field.value).toBe('12.');
  });

  it('uses null for an empty field and NaN for text that is not a number', async () => {
    const { fixture, field } = await render({ value: 10 });

    await type(fixture, field, '');
    expect(fixture.componentInstance.value()).toBeNull();

    await type(fixture, field, 'abc');
    expect(fixture.componentInstance.value()).toBeNaN();
  });

  it('replaces the text when the value changes from outside', async () => {
    const { fixture, field } = await render({ value: 12 });

    fixture.componentRef.setInput('value', null);
    await fixture.whenStable();

    expect(field.value).toBe('');
  });

  it('shows the first error message only once touched', async () => {
    const errors = [{ kind: 'min', message: 'Must be greater than zero' }];
    const { fixture, element } = await render({ errors });

    expect(element.querySelector('.money-input__error')).toBeNull();

    fixture.componentRef.setInput('touched', true);
    await fixture.whenStable();

    expect(element.querySelector('.money-input__error')?.textContent).toBe('Must be greater than zero');
    expect(element.querySelector('input')?.getAttribute('aria-invalid')).toBe('true');
  });

  it('emits touch on blur', async () => {
    const { fixture, field } = await render();
    let touched = 0;
    fixture.componentInstance.touch.subscribe(() => touched++);

    field.dispatchEvent(new Event('blur'));

    expect(touched).toBe(1);
  });
});

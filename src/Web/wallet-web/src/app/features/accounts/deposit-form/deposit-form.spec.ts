import { TestBed } from '@angular/core/testing';
import { DepositForm } from './deposit-form';

describe('DepositForm', () => {
  async function render() {
    const fixture = TestBed.createComponent(DepositForm);
    fixture.componentRef.setInput('currency', 'EUR');
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const submitted: number[] = [];
    fixture.componentInstance.submitted.subscribe((amount) => submitted.push(amount));
    return { fixture, element, submitted };
  }

  async function type(fixture: { whenStable(): Promise<unknown> }, element: HTMLElement, text: string) {
    const field = element.querySelector('input') as HTMLInputElement;
    field.value = text;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }

  async function submit(fixture: { whenStable(): Promise<unknown> }, element: HTMLElement) {
    (element.querySelector('button[type="submit"]') as HTMLButtonElement).click();
    await fixture.whenStable();
  }

  it('emits the amount when it is valid', async () => {
    const { fixture, element, submitted } = await render();

    await type(fixture, element, '12,50');
    await submit(fixture, element);

    expect(submitted).toEqual([12.5]);
  });

  it('shows the error and emits nothing when submitted empty', async () => {
    const { fixture, element, submitted } = await render();

    await submit(fixture, element);

    expect(submitted).toEqual([]);
    expect(element.querySelector('.money-input__error')?.textContent).toBe('Enter an amount');
  });

  it('emits cancelled from the cancel button', async () => {
    const { fixture, element } = await render();
    let cancelled = 0;
    fixture.componentInstance.cancelled.subscribe(() => cancelled++);

    (element.querySelector('button[type="button"]') as HTMLButtonElement).click();

    expect(cancelled).toBe(1);
  });

  it('shows a spinner on Deposit and blocks both buttons while busy', async () => {
    const { fixture, element } = await render();

    fixture.componentRef.setInput('busy', true);
    await fixture.whenStable();

    const submitButton = element.querySelector('button[type="submit"]') as HTMLButtonElement;
    const cancelButton = element.querySelector('button[type="button"]') as HTMLButtonElement;
    expect(submitButton.querySelector('.wl-button__spinner')).not.toBeNull();
    expect(submitButton.disabled).toBe(true);
    expect(cancelButton.disabled).toBe(true);
  });
});

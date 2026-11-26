import { TestBed } from '@angular/core/testing';
import { MoneyDisplay } from './money-display';

describe('MoneyDisplay', () => {
  async function render(amount: number, size?: 'sm' | 'md' | 'lg') {
    const fixture = TestBed.createComponent(MoneyDisplay);
    fixture.componentRef.setInput('amount', amount);
    fixture.componentRef.setInput('currency', 'EUR');
    if (size) {
      fixture.componentRef.setInput('size', size);
    }
    await fixture.whenStable();
    return fixture.nativeElement.querySelector('.money') as HTMLElement;
  }

  it('shows the formatted amount', async () => {
    const element = await render(250);

    expect(element.textContent?.trim()).toBe('€250.00');
    expect(element.classList).not.toContain('money--negative');
  });

  it('highlights negative amounts', async () => {
    const element = await render(-10);

    expect(element.classList).toContain('money--negative');
  });

  it('applies the size', async () => {
    const element = await render(1, 'lg');

    expect(element.classList).toContain('money--lg');
  });
});

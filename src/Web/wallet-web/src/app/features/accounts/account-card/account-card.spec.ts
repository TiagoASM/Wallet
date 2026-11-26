import { TestBed } from '@angular/core/testing';
import { AccountDto } from '../../../api/ledger';
import { AccountCard } from './account-card';

describe('AccountCard', () => {
  it('shows available balance large, plus balance and held amount', async () => {
    const account: AccountDto = {
      id: '1',
      type: 'Customer',
      currency: 'EUR',
      balance: 500,
      heldAmount: 120,
      availableBalance: 380,
      openedAt: '2026-11-26T19:00:00Z',
    };
    const fixture = TestBed.createComponent(AccountCard);
    fixture.componentRef.setInput('account', account);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('.card__title')?.textContent).toBe('Customer · EUR');
    expect(element.querySelector('.account-card__available')?.textContent?.trim()).toBe('€380.00');
    expect(element.querySelector('.account-card__details')?.textContent).toContain('€500.00');
    expect(element.querySelector('.account-card__details')?.textContent).toContain('€120.00');
  });
});

import { TestBed } from '@angular/core/testing';
import { AccountsPage } from './accounts-page';

describe('AccountsPage', () => {
  it('shows the page header', async () => {
    const fixture = TestBed.createComponent(AccountsPage);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('wl-page-header h1')?.textContent).toBe('Accounts');
  });
});

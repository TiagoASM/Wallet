import { TestBed } from '@angular/core/testing';
import { AccountsPage } from './accounts-page';

describe('AccountsPage', () => {
  it('shows the page title', async () => {
    const fixture = TestBed.createComponent(AccountsPage);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('h1')?.textContent).toContain('Accounts');
  });
});

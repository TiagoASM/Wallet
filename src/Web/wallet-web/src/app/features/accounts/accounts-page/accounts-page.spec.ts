import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AccountDto } from '../../../api/ledger';
import { client as ledgerClient } from '../../../api/ledger/client.gen';
import { devUserInterceptor } from '../../../core/auth/dev-user-interceptor';
import { AccountsPage } from './accounts-page';

describe('AccountsPage', () => {
  let backend: HttpTestingController;

  const account: AccountDto = {
    id: 'a1',
    type: 'Customer',
    currency: 'EUR',
    balance: 500,
    heldAmount: 0,
    availableBalance: 500,
    openedAt: '2026-11-26T19:00:00Z',
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(withInterceptors([devUserInterceptor])), provideHttpClientTesting()],
    });
    ledgerClient.setConfig({ httpClient: TestBed.inject(HttpClient) });
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  // whenStable() would wait for the pending HTTP request itself, so render with tick() and answer it first.
  function render() {
    const fixture = TestBed.createComponent(AccountsPage);
    TestBed.tick();
    return fixture;
  }

  it('lists the accounts of the dev user', async () => {
    const fixture = render();

    const request = backend.expectOne('/api/ledger/accounts');
    expect(request.request.headers.get('X-User-Id')).toBe('alice');
    request.flush([account]);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelectorAll('wl-account-card').length).toBe(1);
    expect(fixture.nativeElement.textContent).toContain('€500.00');
  });

  it('shows the empty state when there are no accounts', async () => {
    const fixture = render();

    backend.expectOne('/api/ledger/accounts').flush([]);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('wl-empty-state')?.textContent).toContain('No accounts yet');
  });

  it('opens an account and reloads the list', async () => {
    const fixture = render();
    backend.expectOne('/api/ledger/accounts').flush([]);
    await fixture.whenStable();

    (fixture.nativeElement.querySelector('wl-page-header button') as HTMLButtonElement).click();
    await Promise.resolve();
    backend.expectOne({ method: 'POST', url: '/api/ledger/accounts' }).flush({ id: 'a1' }, { status: 201, statusText: 'Created' });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    backend.expectOne({ method: 'GET', url: '/api/ledger/accounts' }).flush([account]);
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelectorAll('wl-account-card').length).toBe(1);
  });

  it('deposits into an account, closes the form and reloads the balances', async () => {
    const fixture = render();
    backend.expectOne('/api/ledger/accounts').flush([account]);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    (element.querySelector('wl-account-card button') as HTMLButtonElement).click();
    await fixture.whenStable();
    const field = element.querySelector('wl-deposit-form input') as HTMLInputElement;
    field.value = '250';
    field.dispatchEvent(new Event('input'));
    (element.querySelector('wl-deposit-form button[type="submit"]') as HTMLButtonElement).click();
    await new Promise((resolve) => setTimeout(resolve));

    const request = backend.expectOne({ method: 'POST', url: '/api/ledger/accounts/a1/deposits' });
    expect(request.request.body).toEqual({ amount: 250 });
    expect(request.request.headers.get('Idempotency-Key')).toBeTruthy();
    request.flush({ transactionId: 't1', balance: 750, availableBalance: 750 });
    await new Promise((resolve) => setTimeout(resolve));
    TestBed.tick();

    backend.expectOne({ method: 'GET', url: '/api/ledger/accounts' }).flush([{ ...account, balance: 750, availableBalance: 750 }]);
    await fixture.whenStable();

    expect(element.querySelector('wl-deposit-form')).toBeNull();
    expect(element.textContent).toContain('€750.00');
  });

  describe('idempotency key', () => {
    async function openDepositForm() {
      const fixture = render();
      backend.expectOne('/api/ledger/accounts').flush([account]);
      await fixture.whenStable();
      const element = fixture.nativeElement as HTMLElement;
      (element.querySelector('wl-account-card button') as HTMLButtonElement).click();
      await fixture.whenStable();
      return { fixture, element };
    }

    async function submitAndFail(element: HTMLElement, amount: string, status: number): Promise<string | null> {
      const field = element.querySelector('wl-deposit-form input') as HTMLInputElement;
      field.value = amount;
      field.dispatchEvent(new Event('input'));
      (element.querySelector('wl-deposit-form button[type="submit"]') as HTMLButtonElement).click();
      await new Promise((resolve) => setTimeout(resolve));

      const request = backend.expectOne({ method: 'POST', url: '/api/ledger/accounts/a1/deposits' });
      request.flush({ detail: 'failed' }, { status, statusText: 'Error' });
      await new Promise((resolve) => setTimeout(resolve));
      // Re-render so the submit button leaves its loading state before the next submit.
      TestBed.tick();
      return request.request.headers.get('Idempotency-Key');
    }

    it('reuses the same key when retrying after a server error', async () => {
      const { element } = await openDepositForm();

      const first = await submitAndFail(element, '250', 503);
      const retry = await submitAndFail(element, '250', 503);

      expect(retry).toBe(first);
    });

    it('uses a new key after a final answer, so a corrected amount is a new deposit', async () => {
      const { element } = await openDepositForm();

      const first = await submitAndFail(element, '250', 404);
      const next = await submitAndFail(element, '300', 404);

      expect(next).not.toBe(first);
    });
  });
});

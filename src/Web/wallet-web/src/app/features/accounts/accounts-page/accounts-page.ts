import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { getMyAccountsResource } from '../../../api/ledger/@angular/common.gen';
import { deposit, openAccount } from '../../../api/ledger/sdk.gen';
import { DevUser } from '../../../core/auth/dev-user';
import { Button } from '../../../shared/ui/button/button';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { PageHeader } from '../../../shared/ui/page-header/page-header';
import { AccountCard } from '../account-card/account-card';
import { DepositForm } from '../deposit-form/deposit-form';

/** Container: loads the current user's accounts and opens new ones. */
@Component({
  selector: 'wl-accounts-page',
  imports: [PageHeader, EmptyState, Button, AccountCard, DepositForm],
  templateUrl: './accounts-page.html',
  styleUrl: './accounts-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountsPage {
  private readonly devUser = inject(DevUser);

  // Reading userId() makes the resource reload when the dev user changes (the interceptor sends the header).
  protected readonly accounts = getMyAccountsResource(() => (this.devUser.userId() ? {} : undefined));

  protected readonly opening = signal(false);

  /** The account whose deposit form is open; only one at a time. */
  protected readonly depositAccountId = signal<string | null>(null);
  protected readonly depositing = signal(false);

  protected async deposit(accountId: string, amount: number): Promise<void> {
    this.depositing.set(true);
    try {
      const { error } = await deposit({ path: { accountId }, body: { amount } });
      // On error the form stays open so the user can retry; showing the error is the interceptor's job.
      if (!error) {
        this.depositAccountId.set(null);
        this.accounts.reload();
      }
    } finally {
      this.depositing.set(false);
    }
  }

  protected async openAccount(): Promise<void> {
    this.opening.set(true);
    try {
      const { error } = await openAccount({ body: { currency: null } });
      if (!error) {
        this.accounts.reload();
      }
    } finally {
      this.opening.set(false);
    }
  }
}

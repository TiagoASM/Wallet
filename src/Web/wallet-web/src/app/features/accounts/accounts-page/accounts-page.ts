import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { getMyAccountsResource } from '../../../api/ledger/@angular/common.gen';
import { openAccount } from '../../../api/ledger/sdk.gen';
import { DevUser } from '../../../core/auth/dev-user';
import { Button } from '../../../shared/ui/button/button';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { PageHeader } from '../../../shared/ui/page-header/page-header';
import { AccountCard } from '../account-card/account-card';

/** Container: loads the current user's accounts and opens new ones. */
@Component({
  selector: 'wl-accounts-page',
  imports: [PageHeader, EmptyState, Button, AccountCard],
  templateUrl: './accounts-page.html',
  styleUrl: './accounts-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountsPage {
  private readonly devUser = inject(DevUser);

  // Reading userId() makes the resource reload when the dev user changes (the interceptor sends the header).
  protected readonly accounts = getMyAccountsResource(() => (this.devUser.userId() ? {} : undefined));

  protected readonly opening = signal(false);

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

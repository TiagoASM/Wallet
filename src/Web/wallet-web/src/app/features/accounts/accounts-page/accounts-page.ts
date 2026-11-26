import { ChangeDetectionStrategy, Component } from '@angular/core';

/** Container for the accounts feature. Placeholder until shared/ui (E2) and the API client (E3) exist. */
@Component({
  selector: 'wl-accounts-page',
  templateUrl: './accounts-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountsPage {}

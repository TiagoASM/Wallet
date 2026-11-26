import { ChangeDetectionStrategy, Component } from '@angular/core';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { PageHeader } from '../../../shared/ui/page-header/page-header';

/** Container for the accounts feature. Loads real data once the API client exists (E3/E4). */
@Component({
  selector: 'wl-accounts-page',
  imports: [PageHeader, EmptyState],
  templateUrl: './accounts-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountsPage {}

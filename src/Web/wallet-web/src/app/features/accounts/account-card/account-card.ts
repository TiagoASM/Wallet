import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AccountDto } from '../../../api/ledger';
import { Card } from '../../../shared/ui/card/card';
import { MoneyDisplay } from '../../../shared/ui/money-display/money-display';

/** One account: available balance in large, ledger balance and held amount underneath. */
@Component({
  selector: 'wl-account-card',
  imports: [Card, MoneyDisplay],
  templateUrl: './account-card.html',
  styleUrl: './account-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountCard {
  readonly account = input.required<AccountDto>();
}

import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MoneyPipe } from '../../pipes/money-pipe';

export type MoneyDisplaySize = 'sm' | 'md' | 'lg';

/** An amount with its currency; negative amounts are highlighted. */
@Component({
  selector: 'wl-money-display',
  imports: [MoneyPipe],
  template: `<span class="money" [class]="'money--' + size()" [class.money--negative]="isNegative()">{{
    amount() | money: currency()
  }}</span>`,
  styleUrl: './money-display.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MoneyDisplay {
  readonly amount = input.required<number>();
  readonly currency = input.required<string>();
  readonly size = input<MoneyDisplaySize>('md');

  protected readonly isNegative = computed(() => this.amount() < 0);
}

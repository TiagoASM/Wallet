import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { FormField, FormRoot, form } from '@angular/forms/signals';
import { Button } from '../../../shared/ui/button/button';
import { MoneyInput } from '../../../shared/ui/money-input/money-input';
import { moneyAmount } from '../../../shared/utils/validators/money-validators';

/**
 * Presentational: asks for a deposit amount and emits it once valid. The container calls the API;
 * `busy` disables the form while that request runs.
 */
@Component({
  selector: 'wl-deposit-form',
  imports: [FormRoot, FormField, MoneyInput, Button],
  template: `
    <form class="deposit-form" [formRoot]="depositForm">
      <wl-money-input label="Deposit amount" [currency]="currency()" [formField]="depositForm.amount" />
      <div class="deposit-form__actions">
        <button wlButton type="submit" [disabled]="busy()">Deposit</button>
        <button wlButton type="button" variant="ghost" [disabled]="busy()" (click)="cancelled.emit()">Cancel</button>
      </div>
    </form>
  `,
  styleUrl: './deposit-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DepositForm {
  readonly currency = input.required<string>();
  readonly busy = input(false);
  readonly submitted = output<number>();
  readonly cancelled = output<void>();

  private readonly model = signal<{ amount: number | null }>({ amount: null });

  // Submitting marks the field as touched (so errors show) and only runs the action when the form is valid.
  protected readonly depositForm = form(this.model, (path) => moneyAmount(path.amount), {
    submission: {
      action: async () => {
        this.submitted.emit(this.model().amount as number);
        return undefined;
      },
    },
  });
}

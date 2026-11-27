import {
  ChangeDetectionStrategy,
  Component,
  LOCALE_ID,
  computed,
  inject,
  input,
  linkedSignal,
  model,
  output,
} from '@angular/core';
import type { FormValueControl, ValidationError } from '@angular/forms/signals';

let nextId = 0;

/**
 * Labelled amount field. `value` is the amount as a number (`null` when empty, `NaN` when it is not a number).
 * Implements Signal Forms' `FormValueControl`, so `[formField]` binds value, errors, touched and disabled.
 * Errors are only shown once the field is touched.
 */
@Component({
  selector: 'wl-money-input',
  template: `
    <label class="money-input" [for]="id">
      <span class="money-input__label">{{ label() }}</span>
      <span class="money-input__box" [class.money-input__box--invalid]="errorMessage()">
        <span class="money-input__currency">{{ currencySymbol() }}</span>
        <input
          class="money-input__field"
          type="text"
          inputmode="decimal"
          autocomplete="off"
          [id]="id"
          [value]="text()"
          [disabled]="disabled()"
          [attr.aria-invalid]="errorMessage() ? true : null"
          [attr.aria-describedby]="errorMessage() ? errorId : null"
          (input)="onInput($any($event.target).value)"
          (blur)="touch.emit()"
        />
      </span>
      @if (errorMessage(); as message) {
        <span class="money-input__error" [id]="errorId">{{ message }}</span>
      }
    </label>
  `,
  styleUrl: './money-input.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MoneyInput implements FormValueControl<number | null> {
  private readonly locale = inject(LOCALE_ID);

  readonly label = input.required<string>();
  readonly currency = input('EUR');
  readonly value = model<number | null>(null);
  readonly errors = input<readonly ValidationError.WithOptionalFieldTree[]>([]);
  readonly touched = input(false);
  readonly disabled = input(false);
  readonly touch = output<void>();

  protected readonly id = `wl-money-input-${nextId++}`;
  protected readonly errorId = `${this.id}-error`;

  /**
   * What the user sees. Kept separately from `value` so typing "12." or "12,50" is not rewritten to "12" or
   * "12.5" on every keystroke; it is only replaced when the value changes from outside (e.g. a form reset).
   */
  protected readonly text = linkedSignal<number | null, string>({
    source: this.value,
    computation: (value, previous) =>
      previous !== undefined && Object.is(parseAmount(previous.value), value)
        ? previous.value
        : value === null
          ? ''
          : String(value),
  });

  protected readonly currencySymbol = computed(
    () =>
      new Intl.NumberFormat(this.locale, { style: 'currency', currency: this.currency() })
        .formatToParts(0)
        .find((part) => part.type === 'currency')?.value ?? this.currency(),
  );

  protected readonly errorMessage = computed(() =>
    this.touched() ? (this.errors().find((error) => error.message)?.message ?? null) : null,
  );

  protected onInput(text: string): void {
    this.text.set(text);
    this.value.set(parseAmount(text));
  }
}

/** "" → null, "12,50" → 12.5 (comma accepted as decimal separator), "abc" → NaN. */
function parseAmount(text: string): number | null {
  const normalized = text.trim().replace(',', '.');
  if (normalized === '') {
    return null;
  }
  return /^\d*\.?\d*$/.test(normalized) && normalized !== '.' ? Number(normalized) : Number.NaN;
}

import {
  type PathKind,
  type SchemaPath,
  type SchemaPathRules,
  required,
  validate,
} from '@angular/forms/signals';

/** Path of an amount field as `money-input` produces it: `null` when empty, `NaN` when not a number. */
type AmountPath<TPathKind extends PathKind> = SchemaPath<number | null, SchemaPathRules.Supported, TPathKind>;

/** Same limit as the backend `Money` / `NUMBER(19,4)`. */
const maxMoneyDecimals = 4;

function isNumber(value: number | null): value is number {
  return value !== null && !Number.isNaN(value);
}

/** The field must not be empty. `NaN` is left to `validNumber` so it gets its own message. */
export function requiredAmount<TPathKind extends PathKind>(path: AmountPath<TPathKind>): void {
  required(path, { message: 'Enter an amount', when: ({ value }) => !Number.isNaN(value()) });
}

export function validNumber<TPathKind extends PathKind>(path: AmountPath<TPathKind>): void {
  validate(path, ({ value }) =>
    Number.isNaN(value()) ? { kind: 'validNumber', message: 'Enter a valid amount' } : undefined,
  );
}

/** Built-in `min` means "≥"; amounts must be strictly positive. */
export function greaterThanZero<TPathKind extends PathKind>(path: AmountPath<TPathKind>): void {
  validate(path, ({ value }) => {
    const amount = value();
    return isNumber(amount) && amount <= 0
      ? { kind: 'greaterThanZero', message: 'Must be greater than zero' }
      : undefined;
  });
}

export function maxDecimals<TPathKind extends PathKind>(path: AmountPath<TPathKind>, decimals: number): void {
  const factor = 10 ** decimals;
  validate(path, ({ value }) => {
    const amount = value();
    // Rounding to `decimals` places changes the number only if it has more places than allowed.
    return isNumber(amount) && Math.round(amount * factor) / factor !== amount
      ? { kind: 'maxDecimals', message: `At most ${decimals} decimal places` }
      : undefined;
  });
}

/** Every rule an amount of money must follow, for any money form: `form(model, (p) => moneyAmount(p.amount))`. */
export function moneyAmount<TPathKind extends PathKind>(path: AmountPath<TPathKind>): void {
  requiredAmount(path);
  validNumber(path);
  greaterThanZero(path);
  maxDecimals(path, maxMoneyDecimals);
}

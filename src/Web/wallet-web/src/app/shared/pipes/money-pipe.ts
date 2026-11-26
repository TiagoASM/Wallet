import { LOCALE_ID, Pipe, PipeTransform, inject } from '@angular/core';

/**
 * The only way monetary values are formatted (CLAUDE.md section 5.3): 250 + 'EUR' → "€250.00".
 * Amounts arrive as JSON numbers; this is display-only, all arithmetic happens in the backend with decimal.
 */
@Pipe({ name: 'money' })
export class MoneyPipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(amount: number | null | undefined, currency: string): string {
    if (amount === null || amount === undefined) {
      return '';
    }

    return new Intl.NumberFormat(this.locale, {
      style: 'currency',
      currency,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    }).format(amount);
  }
}

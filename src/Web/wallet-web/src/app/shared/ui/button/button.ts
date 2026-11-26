import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost';

/**
 * Styles a native button or link: `<button wlButton variant="secondary">`. Keeping the native element
 * preserves keyboard handling, `disabled`, `type="submit"` and accessibility for free.
 */
@Component({
  selector: 'button[wlButton], a[wlButton]',
  template: '<ng-content />',
  styleUrl: './button.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'wl-button',
    '[class.wl-button--primary]': "variant() === 'primary'",
    '[class.wl-button--secondary]': "variant() === 'secondary'",
    '[class.wl-button--ghost]': "variant() === 'ghost'",
  },
})
export class Button {
  readonly variant = input<ButtonVariant>('primary');
}

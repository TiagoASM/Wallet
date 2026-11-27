import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

export type ButtonVariant = 'primary' | 'secondary' | 'ghost';

/**
 * Styles a native button or link: `<button wlButton variant="secondary">`. Keeping the native element
 * preserves keyboard handling, `type="submit"` and accessibility for free.
 * `loading` shows a spinner and blocks clicks while keeping the normal look, so a slow request does not look
 * like a broken button; `disabled` is the faded "not available" state.
 */
@Component({
  selector: 'button[wlButton], a[wlButton]',
  template: `
    @if (loading()) {
      <span class="wl-button__spinner" aria-hidden="true"></span>
    }
    <ng-content />
  `,
  styleUrl: './button.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'wl-button',
    '[class.wl-button--primary]': "variant() === 'primary'",
    '[class.wl-button--secondary]': "variant() === 'secondary'",
    '[class.wl-button--ghost]': "variant() === 'ghost'",
    '[class.wl-button--loading]': 'loading()',
    // An attribute, not the property: the selector also matches <a>, which has no `disabled` property.
    '[attr.disabled]': "disabled() || loading() ? '' : null",
    '[attr.aria-busy]': 'loading() || null',
  },
})
export class Button {
  readonly variant = input<ButtonVariant>('primary');
  readonly loading = input(false, { transform: booleanAttribute });
  readonly disabled = input(false, { transform: booleanAttribute });
}

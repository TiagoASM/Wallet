import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

export type ToastVariant = 'info' | 'success' | 'danger';

/** One notification message with a close button. Errors are announced immediately to screen readers. */
@Component({
  selector: 'wl-toast',
  template: `
    <div class="toast" [class]="'toast--' + variant()" [attr.role]="variant() === 'danger' ? 'alert' : 'status'">
      <p class="toast__message">{{ message() }}</p>
      <button class="toast__close" type="button" aria-label="Dismiss" (click)="dismissed.emit()">✕</button>
    </div>
  `,
  styleUrl: './toast.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Toast {
  readonly message = input.required<string>();
  readonly variant = input<ToastVariant>('info');
  readonly dismissed = output<void>();
}

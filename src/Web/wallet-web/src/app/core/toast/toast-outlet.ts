import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Toast } from '../../shared/ui/toast/toast';
import { Toasts } from './toasts';

/** Shows the open toasts in the bottom-right corner. Placed once, in the root component. */
@Component({
  selector: 'wl-toast-outlet',
  imports: [Toast],
  template: `
    @for (toast of toasts.all(); track toast.id) {
      <wl-toast [message]="toast.message" [variant]="toast.variant" (dismissed)="toasts.dismiss(toast.id)" />
    }
  `,
  styles: `
    :host {
      position: fixed;
      right: var(--wl-space-4);
      bottom: var(--wl-space-4);
      z-index: var(--wl-z-toast);
      display: flex;
      flex-direction: column;
      gap: var(--wl-space-2);
      width: min(var(--wl-toast-width), calc(100vw - 2 * var(--wl-space-4)));
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ToastOutlet {
  protected readonly toasts = inject(Toasts);
}

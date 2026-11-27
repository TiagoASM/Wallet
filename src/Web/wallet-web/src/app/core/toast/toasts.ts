import { Injectable, signal } from '@angular/core';
import type { ToastVariant } from '../../shared/ui/toast/toast';

export interface ToastMessage {
  readonly id: number;
  readonly message: string;
  readonly variant: ToastVariant;
}

/** Long enough to read a sentence; the user can also close a toast earlier. */
export const toastDurationMs = 6000;

/** The open toasts. Anything in the app can show one; `ToastOutlet` displays them. */
@Injectable({ providedIn: 'root' })
export class Toasts {
  private readonly items = signal<readonly ToastMessage[]>([]);
  private nextId = 0;

  readonly all = this.items.asReadonly();

  show(message: string, variant: ToastVariant = 'info'): void {
    const id = this.nextId++;
    this.items.update((items) => [...items, { id, message, variant }]);
    setTimeout(() => this.dismiss(id), toastDurationMs);
  }

  error(message: string): void {
    this.show(message, 'danger');
  }

  dismiss(id: number): void {
    this.items.update((items) => items.filter((item) => item.id !== id));
  }
}

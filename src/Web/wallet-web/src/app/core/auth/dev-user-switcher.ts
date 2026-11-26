import { ChangeDetectionStrategy, Component, inject, linkedSignal } from '@angular/core';
import { TextInput } from '../../shared/ui/text-input/text-input';
import { DevUser } from './dev-user';

/** TEMPORARY, testing only: choose which user the app pretends to be (X-User-Id). Removed with Keycloak. */
@Component({
  selector: 'wl-dev-user-switcher',
  imports: [TextInput],
  template: `<wl-text-input label="Acting as" [inline]="true" [(value)]="draft" (committed)="apply($event)" />`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DevUserSwitcher {
  private readonly devUser = inject(DevUser);

  /** What is being typed; follows the stored user until edited. */
  protected readonly draft = linkedSignal(() => this.devUser.userId());

  protected apply(userId: string): void {
    if (userId.trim() && userId.trim() !== this.devUser.userId()) {
      this.devUser.set(userId);
    }
  }
}

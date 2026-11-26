import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Shown instead of a list when there is nothing yet; projects an optional call-to-action. */
@Component({
  selector: 'wl-empty-state',
  template: `
    <div class="empty-state">
      <p class="empty-state__title">{{ title() }}</p>
      @if (message()) {
        <p class="empty-state__message">{{ message() }}</p>
      }
      <ng-content />
    </div>
  `,
  styleUrl: './empty-state.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly title = input.required<string>();
  readonly message = input<string>();
}

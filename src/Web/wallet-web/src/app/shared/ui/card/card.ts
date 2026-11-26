import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** A surface that groups related content, with an optional title. */
@Component({
  selector: 'wl-card',
  template: `
    <section class="card">
      @if (title()) {
        <h2 class="card__title">{{ title() }}</h2>
      }
      <ng-content />
    </section>
  `,
  styleUrl: './card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Card {
  readonly title = input<string>();
}

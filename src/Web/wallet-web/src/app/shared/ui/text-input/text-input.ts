import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';

let nextId = 0;

/** Labelled single-line text field. `value` is two-way (`[(value)]`); `committed` fires on Enter or blur. */
@Component({
  selector: 'wl-text-input',
  template: `
    <label class="text-input" [class.text-input--inline]="inline()">
      <span class="text-input__label">{{ label() }}</span>
      <input
        class="text-input__field"
        [id]="id"
        [value]="value()"
        [placeholder]="placeholder()"
        (input)="value.set($any($event.target).value)"
        (keydown.enter)="committed.emit(value())"
        (blur)="committed.emit(value())"
      />
    </label>
  `,
  styleUrl: './text-input.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextInput {
  readonly label = input.required<string>();
  readonly placeholder = input('');
  /** Label next to the field instead of above it (e.g. in the topbar). */
  readonly inline = input(false);
  readonly value = model('');
  readonly committed = output<string>();

  protected readonly id = `wl-text-input-${nextId++}`;
}

import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'wl-topbar',
  templateUrl: './topbar.html',
  styleUrl: './topbar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Topbar {
  readonly appName = input.required<string>();
}

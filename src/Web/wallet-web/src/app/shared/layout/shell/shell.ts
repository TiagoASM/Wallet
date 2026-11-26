import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { DevUserSwitcher } from '../../../core/auth/dev-user-switcher';
import { NavItem } from '../nav-item';
import { Sidebar } from '../sidebar/sidebar';
import { Topbar } from '../topbar/topbar';

/** Page frame shared by every feature: topbar, sidebar and the routed content. */
@Component({
  selector: 'wl-shell',
  imports: [RouterOutlet, Sidebar, Topbar, DevUserSwitcher],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  protected readonly navItems: readonly NavItem[] = [{ label: 'Accounts', path: '/accounts' }];
}

import { TestBed } from '@angular/core/testing';
import { Topbar } from './topbar';

describe('Topbar', () => {
  it('shows the application name', async () => {
    const fixture = TestBed.createComponent(Topbar);
    fixture.componentRef.setInput('appName', 'Wallet');
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.topbar__brand')?.textContent).toContain('Wallet');
  });
});

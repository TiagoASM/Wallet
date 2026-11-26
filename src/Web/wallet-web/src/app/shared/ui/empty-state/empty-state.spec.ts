import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { EmptyState } from './empty-state';

@Component({
  imports: [EmptyState],
  template: `<wl-empty-state title="No accounts yet" message="Open one to start."><button id="cta">Open</button></wl-empty-state>`,
})
class Host {}

describe('EmptyState', () => {
  it('shows title, message and the projected call-to-action', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('.empty-state__title')?.textContent).toBe('No accounts yet');
    expect(element.querySelector('.empty-state__message')?.textContent).toBe('Open one to start.');
    expect(element.querySelector('#cta')).not.toBeNull();
  });
});

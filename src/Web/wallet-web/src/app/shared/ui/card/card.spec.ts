import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Card } from './card';

@Component({
  imports: [Card],
  template: `
    <wl-card id="titled" title="Balance"><p>content</p></wl-card>
    <wl-card id="untitled"><p>content</p></wl-card>
  `,
})
class Host {}

describe('Card', () => {
  it('shows the title only when given and projects the content', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('#titled .card__title')?.textContent).toBe('Balance');
    expect(element.querySelector('#untitled .card__title')).toBeNull();
    expect(element.querySelector('#untitled p')?.textContent).toBe('content');
  });
});

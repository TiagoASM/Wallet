import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button } from './button';

@Component({
  imports: [Button],
  template: `
    <button wlButton id="primary">Save</button>
    <button wlButton variant="secondary" id="secondary" disabled>Cancel</button>
  `,
})
class Host {}

describe('Button', () => {
  async function render() {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  }

  it('is primary by default and keeps the projected label', async () => {
    const button = (await render()).querySelector('#primary') as HTMLButtonElement;

    expect(button.classList).toContain('wl-button--primary');
    expect(button.textContent?.trim()).toBe('Save');
  });

  it('applies the variant and keeps native attributes', async () => {
    const button = (await render()).querySelector('#secondary') as HTMLButtonElement;

    expect(button.classList).toContain('wl-button--secondary');
    expect(button.disabled).toBe(true);
  });
});

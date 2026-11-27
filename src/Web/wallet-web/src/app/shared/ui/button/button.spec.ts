import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Button } from './button';

@Component({
  imports: [Button],
  template: `
    <button wlButton id="primary">Save</button>
    <button wlButton variant="secondary" id="secondary" disabled>Cancel</button>
    <button wlButton id="loading" [loading]="loading()" (click)="clicks = clicks + 1">Deposit</button>
  `,
})
class Host {
  readonly loading = signal(false);
  clicks = 0;
}

describe('Button', () => {
  async function render() {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('is primary by default and keeps the projected label', async () => {
    const button = (await render()).element.querySelector('#primary') as HTMLButtonElement;

    expect(button.classList).toContain('wl-button--primary');
    expect(button.textContent?.trim()).toBe('Save');
    expect(button.querySelector('.wl-button__spinner')).toBeNull();
  });

  it('applies the variant and the disabled attribute', async () => {
    const button = (await render()).element.querySelector('#secondary') as HTMLButtonElement;

    expect(button.classList).toContain('wl-button--secondary');
    expect(button.disabled).toBe(true);
  });

  it('shows a spinner and blocks clicks while loading, then recovers', async () => {
    const { fixture, element } = await render();
    const button = element.querySelector('#loading') as HTMLButtonElement;

    fixture.componentInstance.loading.set(true);
    await fixture.whenStable();
    button.click();

    expect(button.querySelector('.wl-button__spinner')).not.toBeNull();
    expect(button.classList).toContain('wl-button--loading');
    expect(button.getAttribute('aria-busy')).toBe('true');
    expect(button.disabled).toBe(true);
    expect(button.textContent?.trim()).toBe('Deposit');
    expect(fixture.componentInstance.clicks).toBe(0);

    fixture.componentInstance.loading.set(false);
    await fixture.whenStable();
    button.click();

    expect(button.querySelector('.wl-button__spinner')).toBeNull();
    expect(button.hasAttribute('aria-busy')).toBe(false);
    expect(fixture.componentInstance.clicks).toBe(1);
  });
});

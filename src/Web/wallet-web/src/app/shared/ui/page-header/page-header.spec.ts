import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PageHeader } from './page-header';

@Component({
  imports: [PageHeader],
  template: `<wl-page-header title="Accounts" subtitle="Your wallets"><button id="action">New</button></wl-page-header>`,
})
class Host {}

describe('PageHeader', () => {
  it('shows title, subtitle and projected actions', async () => {
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h1')?.textContent).toBe('Accounts');
    expect(element.querySelector('.page-header__subtitle')?.textContent).toBe('Your wallets');
    expect(element.querySelector('.page-header__actions #action')).not.toBeNull();
  });

  it('omits the subtitle when not given', async () => {
    const fixture = TestBed.createComponent(PageHeader);
    fixture.componentRef.setInput('title', 'Accounts');
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.page-header__subtitle')).toBeNull();
  });
});

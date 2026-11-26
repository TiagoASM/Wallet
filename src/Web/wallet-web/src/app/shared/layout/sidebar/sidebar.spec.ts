import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Sidebar } from './sidebar';

describe('Sidebar', () => {
  it('renders one link per navigation item', async () => {
    TestBed.configureTestingModule({ imports: [Sidebar], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(Sidebar);
    fixture.componentRef.setInput('items', [
      { label: 'Accounts', path: '/accounts' },
      { label: 'Transfers', path: '/transfers' },
    ]);
    await fixture.whenStable();

    const links = Array.from(fixture.nativeElement.querySelectorAll('a')) as HTMLAnchorElement[];

    expect(links.map((link) => link.textContent?.trim())).toEqual(['Accounts', 'Transfers']);
    expect(links[0].getAttribute('href')).toBe('/accounts');
  });
});

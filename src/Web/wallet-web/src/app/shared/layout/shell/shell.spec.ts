import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Shell } from './shell';

describe('Shell', () => {
  it('renders the topbar, the sidebar and a router outlet for the content', async () => {
    TestBed.configureTestingModule({ imports: [Shell], providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(Shell);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('wl-topbar')).not.toBeNull();
    expect(element.querySelector('wl-sidebar a[href="/accounts"]')).not.toBeNull();
    expect(element.querySelector('main router-outlet')).not.toBeNull();
  });
});

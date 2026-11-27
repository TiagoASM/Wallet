import { TestBed } from '@angular/core/testing';
import { Toast } from './toast';

describe('Toast', () => {
  async function render(variant: 'info' | 'success' | 'danger') {
    const fixture = TestBed.createComponent(Toast);
    fixture.componentRef.setInput('message', 'Something happened');
    fixture.componentRef.setInput('variant', variant);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  }

  it('shows the message with the variant style', async () => {
    const { element } = await render('success');

    expect(element.querySelector('.toast__message')?.textContent).toBe('Something happened');
    expect(element.querySelector('.toast')?.classList).toContain('toast--success');
    expect(element.querySelector('.toast')?.getAttribute('role')).toBe('status');
  });

  it('uses the alert role for errors', async () => {
    const { element } = await render('danger');

    expect(element.querySelector('.toast')?.getAttribute('role')).toBe('alert');
  });

  it('emits dismissed from the close button', async () => {
    const { fixture, element } = await render('info');
    let dismissed = 0;
    fixture.componentInstance.dismissed.subscribe(() => dismissed++);

    (element.querySelector('button') as HTMLButtonElement).click();

    expect(dismissed).toBe(1);
  });
});

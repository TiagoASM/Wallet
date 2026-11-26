import { TestBed } from '@angular/core/testing';
import { TextInput } from './text-input';

describe('TextInput', () => {
  async function render() {
    const fixture = TestBed.createComponent(TextInput);
    fixture.componentRef.setInput('label', 'Acting as');
    fixture.componentRef.setInput('value', 'alice');
    await fixture.whenStable();
    const field = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    return { fixture, field };
  }

  it('shows the label and the initial value', async () => {
    const { fixture, field } = await render();

    expect(fixture.nativeElement.querySelector('.text-input__label')?.textContent).toBe('Acting as');
    expect(field.value).toBe('alice');
  });

  it('updates the value while typing and emits committed on Enter', async () => {
    const { fixture, field } = await render();
    const committed: string[] = [];
    fixture.componentInstance.committed.subscribe((value) => committed.push(value));

    field.value = 'Tiago';
    field.dispatchEvent(new Event('input'));
    field.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));

    expect(fixture.componentInstance.value()).toBe('Tiago');
    expect(committed).toEqual(['Tiago']);
  });
});

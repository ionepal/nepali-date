import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { NepaliDate } from '@ionepal/nepali-date';
import { NpDateInputComponent } from './np-date-input.component';
import type { NpDateRange } from './types';

const TODAY = '2082-01-10';
const rootOf = (el: HTMLElement): ParentNode => el.shadowRoot ?? el;

describe('NpDateInputComponent', () => {
  let fixture: ComponentFixture<NpDateInputComponent>;
  let comp: NpDateInputComponent;

  const root = (): ParentNode => rootOf(fixture.nativeElement as HTMLElement);
  const input = (): HTMLInputElement => root().querySelector('.np-input') as HTMLInputElement;
  /** The calendar inside the popup (nested <np-date-picker>). */
  const cal = (): ParentNode => rootOf(root().querySelector('np-date-picker') as HTMLElement);
  const cell = (iso: string): HTMLElement => cal().querySelector(`.np-day[data-iso="${iso}"]`) as HTMLElement;
  const set = (name: string, value: unknown): void => { fixture.componentRef.setInput(name, value); fixture.detectChanges(); };
  const type = (text: string): void => {
    input().value = text;
    input().dispatchEvent(new Event('input'));
    input().dispatchEvent(new Event('change'));
    fixture.detectChanges();
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [NpDateInputComponent] }).compileComponents();
    fixture = TestBed.createComponent(NpDateInputComponent);
    comp = fixture.componentInstance;
    fixture.componentRef.setInput('today', TODAY);
    fixture.componentRef.setInput('language', 'en');
    fixture.detectChanges();
  });

  it('shows the language placeholder and the value with displayFormat', () => {
    expect(input().placeholder).toBe('Select date');
    set('value', '2082-01-05');
    expect(input().value).toBe('5 Baisakh 2082');
    set('language', 'ne');
    expect(input().value).toBe('५ वैशाख २०८२');
    set('displayFormat', 'yyyy-MM-dd');
    expect(input().value).toBe('२०८२-०१-०५');
  });

  it('parses typed dates (ISO, slashes, Devanagari, month names) and flags invalid text', () => {
    const got: (NepaliDate | null)[] = [];
    comp.dateChange.subscribe((d) => got.push(d));
    type('2082/02/03');
    expect(comp.value!.toString()).toBe('2082-02-03');
    expect(input().value).toBe('3 Jestha 2082');
    type('२०८२-०२-०४');
    expect(comp.value!.toString()).toBe('2082-02-04');
    type('5 Asar 2082');
    expect(comp.value!.toString()).toBe('2082-03-05');
    expect(got.length).toBe(3);
    type('2082-13-01');
    expect(input().getAttribute('aria-invalid')).toBe('true');
    expect(comp.validate(new FormControl())).toEqual({ npDateInvalid: true });
    expect(comp.value!.toString()).toBe('2082-03-05');
    type('');
    expect(comp.value).toBeNull();
    expect(comp.validate(new FormControl())).toBeNull();
  });

  it('opens, picks a day, closes and emits opened/closed', () => {
    let opened = 0;
    let closed = 0;
    comp.opened.subscribe(() => opened++);
    comp.closed.subscribe(() => closed++);
    set('value', '2082-01-05');
    (root().querySelector('.np-toggle') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(comp.isOpen()).toBeTrue();
    expect(opened).toBe(1);
    expect(input().getAttribute('aria-expanded')).toBe('true');
    cell('2082-01-07').click();
    fixture.detectChanges();
    expect(comp.isOpen()).toBeFalse();
    expect(closed).toBe(1);
    expect(comp.value!.toString()).toBe('2082-01-07');
    expect(input().value).toBe('7 Baisakh 2082');
  });

  it('ArrowDown opens, Escape closes, outside pointerdown closes', () => {
    input().dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', bubbles: true, cancelable: true }));
    fixture.detectChanges();
    expect(comp.isOpen()).toBeTrue();
    const active = (cal() as ShadowRoot).activeElement as HTMLElement;
    expect(active.classList.contains('np-day')).toBeTrue();
    active.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, composed: true, cancelable: true }));
    fixture.detectChanges();
    expect(comp.isOpen()).toBeFalse();
    comp.open();
    document.body.dispatchEvent(new PointerEvent('pointerdown', { bubbles: true, composed: true }));
    fixture.detectChanges();
    expect(comp.isOpen()).toBeFalse();
  });

  it('with Cancel / OK the value changes only on OK', () => {
    set('value', '2082-01-05');
    set('showConfirmButtons', true);
    comp.open();
    fixture.detectChanges();
    cell('2082-01-09').click();
    fixture.detectChanges();
    expect(comp.isOpen()).toBeTrue();
    expect(comp.value!.toString()).toBe('2082-01-05');
    (cal().querySelector('.np-ok-btn') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(comp.value!.toString()).toBe('2082-01-09');
    expect(comp.isOpen()).toBeFalse();
  });

  it('range mode closes after the second pick and shows both dates', () => {
    const ranges: NpDateRange[] = [];
    comp.rangeChange.subscribe((r) => ranges.push(r));
    set('mode', 'range');
    set('displayFormat', 'yyyy-MM-dd');
    comp.open();
    fixture.detectChanges();
    cell('2082-01-12').click();
    fixture.detectChanges();
    expect(comp.isOpen()).toBeTrue();
    cell('2082-01-03').click();
    fixture.detectChanges();
    expect(comp.isOpen()).toBeFalse();
    expect(input().value).toBe('2082-01-03 – 2082-01-12');
    expect(ranges.length).toBe(1);
  });

  it('does not open when disabled or read-only', () => {
    set('disabled', true);
    comp.open();
    expect(comp.isOpen()).toBeFalse();
    expect(input().disabled).toBeTrue();
    set('disabled', false);
    set('readOnly', true);
    comp.open();
    expect(comp.isOpen()).toBeFalse();
  });

  it('uses the same theme variables and dark preset', () => {
    set('theme', 'dark');
    expect(root().querySelector('.np-root')!.classList.contains('np-dark')).toBeTrue();
    (fixture.nativeElement as HTMLElement).style.setProperty('--np-border', 'rgb(1, 2, 3)');
    expect(getComputedStyle(root().querySelector('.np-field') as HTMLElement).borderTopColor).toBe('rgb(1, 2, 3)');
  });
});

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, NpDateInputComponent],
  template: `<np-date-input [formControl]="due" language="en" today="2082-01-10"></np-date-input>`,
})
class ReactiveInputHostComponent {
  readonly due = new FormControl<NepaliDate | null>(null, Validators.required);
}

describe('NpDateInputComponent with reactive forms', () => {
  it('writes, reads, validates and disables', async () => {
    await TestBed.configureTestingModule({ imports: [ReactiveInputHostComponent] }).compileComponents();
    const fixture = TestBed.createComponent(ReactiveInputHostComponent);
    fixture.detectChanges();
    const host = fixture.componentInstance;
    const el = (fixture.nativeElement as HTMLElement).querySelector('np-date-input') as HTMLElement;
    const input = rootOf(el).querySelector('.np-input') as HTMLInputElement;
    expect(host.due.valid).toBeFalse();
    host.due.setValue(NepaliDate.of(2082, 4, 1));
    fixture.detectChanges();
    expect(input.value).toBe('1 Shrawan 2082');
    input.value = '2082-04-15';
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(host.due.value!.toString()).toBe('2082-04-15');
    input.value = 'not a date';
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(host.due.hasError('npDateInvalid')).toBeTrue();
    host.due.disable();
    fixture.detectChanges();
    expect(input.disabled).toBeTrue();
  });
});

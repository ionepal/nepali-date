import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { NepaliDate } from '@ionepal/nepali-date';
import { NpDatePickerComponent } from './np-date-picker.component';
import type { NpDateRange, NpDateValue, NpMonthChange } from './types';

const TODAY = '2082-01-10';
const D = (s: string): NepaliDate => NepaliDate.parse(s);
const rootOf = (el: HTMLElement): ParentNode => el.shadowRoot ?? el;

function key(target: Element, k: string, shiftKey = false): void {
  target.dispatchEvent(new KeyboardEvent('keydown', { key: k, shiftKey, bubbles: true, composed: true, cancelable: true }));
}

describe('NpDatePickerComponent', () => {
  let fixture: ComponentFixture<NpDatePickerComponent>;
  let comp: NpDatePickerComponent;

  const root = (): ParentNode => rootOf(fixture.nativeElement as HTMLElement);
  const q = <T extends HTMLElement = HTMLElement>(sel: string): T | null => root().querySelector<T>(sel);
  const qa = (sel: string): HTMLElement[] => Array.from(root().querySelectorAll<HTMLElement>(sel));
  const cell = (iso: string): HTMLElement | null => q(`.np-day[data-iso="${iso}"]`);
  const title = (): string => (q('.np-title-text')?.textContent ?? '').trim();
  const set = (name: string, value: unknown): void => { fixture.componentRef.setInput(name, value); fixture.detectChanges(); };
  const click = (el: HTMLElement | null): void => { expect(el).withContext('element exists').toBeTruthy(); el!.click(); fixture.detectChanges(); };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [NpDatePickerComponent] }).compileComponents();
    fixture = TestBed.createComponent(NpDatePickerComponent);
    comp = fixture.componentInstance;
    fixture.componentRef.setInput('today', TODAY);
    fixture.componentRef.setInput('language', 'en');
    fixture.componentRef.setInput('value', '2082-01-05');
    fixture.detectChanges();
  });

  it('uses a shadow root with the shared stylesheet', () => {
    expect((fixture.nativeElement as HTMLElement).shadowRoot).toBeTruthy();
    expect(q('.np-root')).toBeTruthy();
  });

  for (let fdow = 0; fdow <= 6; fdow++) {
    it(`places 1 Baisakh 2082 (a Monday) correctly with firstDayOfWeek=${fdow}`, () => {
      set('firstDayOfWeek', fdow);
      const rows = qa('.np-grid [role="row"]');
      expect(rows.length).toBe(7);
      const firstWeek = Array.from(rows[1].children);
      expect(firstWeek.indexOf(cell('2082-01-01')!)).toBe(((1 - fdow) % 7 + 7) % 7);
      expect(qa('.np-weekday')[0].getAttribute('aria-label')).toBe(['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'][fdow]);
      expect(qa('.np-day').length).toBe(42);
    });
  }

  it('navigates across the year end and emits monthChange', () => {
    const months: NpMonthChange[] = [];
    comp.monthChange.subscribe((m) => months.push(m));
    set('value', '2082-12-15');
    expect(title()).toBe('Chaitra 2082');
    click(q('.np-next'));
    expect(title()).toBe('Baisakh 2083');
    expect(months[0]).toEqual({ year: 2083, month: 1 });
    click(q('.np-prev'));
    expect(title()).toBe('Chaitra 2082');
  });

  it('quick navigation through month and year grids', () => {
    click(q('.np-title'));
    expect(qa('.np-month').length).toBe(12);
    click(q('.np-month[data-month="5"]'));
    expect(title()).toBe('Bhadra 2082');
    click(q('.np-title'));
    click(q('.np-title'));
    expect(title()).toBe('2080–2099');
    click(q('.np-year[data-year="2090"]'));
    click(q('.np-month[data-month="1"]'));
    expect(title()).toBe('Baisakh 2090');
  });

  it('respects minDate / maxDate', () => {
    set('minDate', '2082-01-10');
    set('maxDate', '2082-02-20');
    set('value', '2082-01-15');
    expect(q<HTMLButtonElement>('.np-prev')!.disabled).toBeTrue();
    expect(cell('2082-01-09')!.getAttribute('aria-disabled')).toBe('true');
    click(cell('2082-01-09'));
    expect(comp.value!.toString()).toBe('2082-01-15');
    click(q('.np-next'));
    expect(q<HTMLButtonElement>('.np-next')!.disabled).toBeTrue();
  });

  it('isDateDisabled blocks selection', () => {
    set('isDateDisabled', (d: NepaliDate) => d.weekday === 6);
    expect(cell('2082-01-06')!.getAttribute('aria-disabled')).toBe('true');
    click(cell('2082-01-06'));
    expect(comp.value!.toString()).toBe('2082-01-05');
  });

  it('emits valueChange / dateChange with a NepaliDate', () => {
    const got: (NepaliDate | null)[] = [];
    comp.dateChange.subscribe((d) => got.push(d));
    click(cell('2082-01-20'));
    expect(got.length).toBe(1);
    expect(got[0] instanceof NepaliDate).toBeTrue();
    expect(got[0]!.toString()).toBe('2082-01-20');
    expect(cell('2082-01-20')!.classList.contains('np-selected')).toBeTrue();
  });

  it('range: swaps when the end is before the start, third pick starts a new range', () => {
    const ranges: NpDateRange[] = [];
    comp.rangeChange.subscribe((r) => ranges.push(r));
    set('mode', 'range');
    click(cell('2082-01-10'));
    click(cell('2082-01-05'));
    expect(comp.rangeStart!.toString()).toBe('2082-01-05');
    expect(comp.rangeEnd!.toString()).toBe('2082-01-10');
    expect(qa('.np-day.np-in-range').length).toBe(6);
    expect(ranges.length).toBe(2);
    click(cell('2082-01-20'));
    expect(comp.rangeStart!.toString()).toBe('2082-01-20');
    expect(comp.rangeEnd).toBeNull();
  });

  it('language and digits', () => {
    set('language', 'ne');
    expect(title()).toBe('वैशाख २०८२');
    expect(cell('2082-01-01')!.getAttribute('aria-label')).toBe('सोमबार, १ वैशाख २०८२');
    set('devanagariDigits', false);
    expect(title()).toBe('वैशाख 2082');
    set('language', 'hi');
    set('devanagariDigits', null);
    expect(q('.np-today-btn')!.textContent!.trim()).toBe('आज');
    expect(qa('.np-weekday')[0].textContent!.trim()).toBe('रवि');
  });

  it('showAdDates shows AD days and months', () => {
    set('showAdDates', true);
    expect(q('.np-ad-title')!.textContent!.trim()).toBe('Apr–May 2025');
    expect(cell('2082-01-01')!.querySelector('.np-day-ad')!.textContent).toBe('14');
  });

  it('theme variables reach the computed style; dark preset; customTheme', () => {
    const host = fixture.nativeElement as HTMLElement;
    host.style.setProperty('--np-primary', 'rgb(1, 2, 3)');
    fixture.detectChanges();
    expect(getComputedStyle(cell('2082-01-05')!).backgroundColor).toBe('rgb(1, 2, 3)');
    host.style.removeProperty('--np-primary');
    set('theme', 'dark');
    expect(getComputedStyle(q('.np-calendar')!).backgroundColor).toBe('rgb(27, 31, 39)');
    set('customTheme', { primaryColor: 'rgb(9, 8, 7)', cellSize: 44 });
    expect(getComputedStyle(cell('2082-01-05')!).backgroundColor).toBe('rgb(9, 8, 7)');
    expect(getComputedStyle(cell('2082-01-05')!).width).toBe('44px');
  });

  it('keyboard: arrows, PageDown, Shift+PageDown, Home/End, Enter', () => {
    set('value', '2082-01-10');
    cell('2082-01-10')!.focus();
    const active = (): HTMLElement => ((fixture.nativeElement as HTMLElement).shadowRoot!.activeElement as HTMLElement);
    key(active(), 'ArrowRight'); expect(active().dataset['iso']).toBe('2082-01-11');
    key(active(), 'ArrowDown'); expect(active().dataset['iso']).toBe('2082-01-18');
    key(active(), 'Home'); expect(active().dataset['iso']).toBe('2082-01-14');
    key(active(), 'End'); expect(active().dataset['iso']).toBe('2082-01-20');
    key(active(), 'PageDown'); expect(active().dataset['iso']).toBe('2082-02-20');
    key(active(), 'PageDown', true); expect(active().dataset['iso']).toBe('2083-02-20');
    key(active(), 'Enter');
    fixture.detectChanges();
    expect(comp.value!.toString()).toBe('2083-02-20');
  });

  it('text from dayDecorator is rendered as text', () => {
    set('dayDecorator', (d: NepaliDate) => (d.day === 2 ? { label: '<b>x</b>', cssClass: 'holiday', dotColor: 'red' } : null));
    const c = cell('2082-01-02')!;
    expect(c.querySelector('b')).toBeNull();
    expect(c.querySelector('.np-day-label')!.textContent).toBe('<b>x</b>');
    expect(c.getAttribute('part')!.split(' ')).toContain('holiday');
  });
});

@Component({
  standalone: true,
  imports: [FormsModule, NpDatePickerComponent],
  template: `<np-date-picker [(ngModel)]="date" language="en" today="2082-01-10"></np-date-picker>`,
})
class NgModelHostComponent {
  date: NepaliDate | null = NepaliDate.of(2082, 1, 5);
}

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, NpDatePickerComponent],
  template: `<np-date-picker mode="range" [formControl]="range" language="en" today="2082-01-10"></np-date-picker>`,
})
class ReactiveHostComponent {
  readonly range = new FormControl<NpDateValue>({ start: NepaliDate.of(2082, 1, 3), end: NepaliDate.of(2082, 1, 6) });
}

describe('NpDatePickerComponent forms', () => {
  it('works with ngModel', async () => {
    await TestBed.configureTestingModule({ imports: [NgModelHostComponent] }).compileComponents();
    const fixture = TestBed.createComponent(NgModelHostComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    const picker = (fixture.nativeElement as HTMLElement).querySelector('np-date-picker') as HTMLElement;
    const r = rootOf(picker);
    expect(r.querySelector('.np-day[data-iso="2082-01-05"]')!.classList.contains('np-selected')).toBeTrue();
    (r.querySelector('.np-day[data-iso="2082-01-09"]') as HTMLElement).click();
    fixture.detectChanges();
    expect(fixture.componentInstance.date!.toString()).toBe('2082-01-09');
  });

  it('works with reactive forms in range mode, including disable()', async () => {
    await TestBed.configureTestingModule({ imports: [ReactiveHostComponent] }).compileComponents();
    const fixture = TestBed.createComponent(ReactiveHostComponent);
    fixture.detectChanges();
    const picker = (fixture.nativeElement as HTMLElement).querySelector('np-date-picker') as HTMLElement;
    const r = rootOf(picker);
    expect(r.querySelectorAll('.np-day.np-in-range').length).toBe(4);
    (r.querySelector('.np-day[data-iso="2082-01-20"]') as HTMLElement).click();
    (r.querySelector('.np-day[data-iso="2082-01-15"]') as HTMLElement).click();
    fixture.detectChanges();
    const v = fixture.componentInstance.range.value as NpDateRange;
    expect(v.start!.toString()).toBe('2082-01-15');
    expect(v.end!.toString()).toBe('2082-01-20');
    fixture.componentInstance.range.disable();
    fixture.detectChanges();
    expect(r.querySelector('.np-root')!.classList.contains('np-is-disabled')).toBeTrue();
  });
});

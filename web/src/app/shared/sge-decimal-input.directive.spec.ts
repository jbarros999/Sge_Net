import { Component } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { SgeDecimalInputDirective } from './sge-decimal-input.directive';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, SgeDecimalInputDirective],
  template: '<input type="text" inputmode="decimal" sgeDecimalInput min="0" [formControl]="control" />',
})
class DecimalInputHost {
  readonly control = new FormControl<number | null>(12.5);
}

describe('SgeDecimalInputDirective', () => {
  it('displays two decimals without rounding the stored value', async () => {
    await TestBed.configureTestingModule({ imports: [DecimalInputHost] }).compileComponents();
    const fixture = TestBed.createComponent(DecimalInputHost);
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    expect(input.value).toBe('12,50');
    expect(fixture.componentInstance.control.value).toBe(12.5);

    fixture.componentInstance.control.setValue(12.345);
    fixture.detectChanges();
    expect(input.value).toBe('12,35');
    expect(fixture.componentInstance.control.value).toBe(12.345);
  });

  it('parses comma decimals and validates the configured minimum', async () => {
    await TestBed.configureTestingModule({ imports: [DecimalInputHost] }).compileComponents();
    const fixture = TestBed.createComponent(DecimalInputHost);
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    input.value = '1.234,5';
    input.dispatchEvent(new Event('input'));
    expect(fixture.componentInstance.control.value).toBe(1234.5);
    input.dispatchEvent(new Event('blur'));
    expect(input.value).toBe('1234,50');

    input.value = '-1';
    input.dispatchEvent(new Event('input'));
    expect(fixture.componentInstance.control.invalid).toBeTrue();

    input.value = 'not a number';
    input.dispatchEvent(new Event('input'));
    expect(fixture.componentInstance.control.invalid).toBeTrue();

    input.value = '';
    input.dispatchEvent(new Event('input'));
    expect(fixture.componentInstance.control.valid).toBeTrue();

    input.value = 'invalid again';
    input.dispatchEvent(new Event('input'));
    fixture.componentInstance.control.setValue(2);
    fixture.detectChanges();
    expect(fixture.componentInstance.control.valid).toBeTrue();
    expect(input.value).toBe('2,00');
  });
});

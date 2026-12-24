import { Directive, ElementRef, forwardRef, HostListener, Input, Renderer2 } from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';

@Directive({
  selector: 'input[sgeDecimalInput]',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => SgeDecimalInputDirective),
    multi: true,
  }, {
    provide: NG_VALIDATORS,
    useExisting: forwardRef(() => SgeDecimalInputDirective),
    multi: true,
  }],
})
export class SgeDecimalInputDirective implements ControlValueAccessor, Validator {
  private onChange: (value: number | null) => void = () => {};
  private onTouched: () => void = () => {};
  private onValidatorChange: () => void = () => {};
  private minimum: number | null = null;
  private invalidInput = false;

  @Input()
  set min(value: string | number | null) {
    this.minimum = value === null ? null : Number(value);
    this.onValidatorChange();
  }

  constructor(
    private readonly element: ElementRef<HTMLInputElement>,
    private readonly renderer: Renderer2,
  ) {}

  writeValue(value: number | null): void {
    if (this.invalidInput) {
      this.invalidInput = false;
      this.onValidatorChange();
    }

    const number = value == null ? null : Number(value);
    this.renderer.setProperty(
      this.element.nativeElement,
      'value',
      number !== null && Number.isFinite(number) ? this.format(number) : '',
    );
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.renderer.setProperty(this.element.nativeElement, 'disabled', disabled);
  }

  validate(control: AbstractControl): ValidationErrors | null {
    if (this.invalidInput) {
      return { number: { actual: this.element.nativeElement.value } };
    }

    const value = typeof control.value === 'number'
      ? control.value
      : this.parse(String(control.value ?? ''));
    return this.minimum !== null && value !== null && value < this.minimum
      ? { min: { min: this.minimum, actual: value } }
      : null;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  @HostListener('input')
  onInput(): void {
    const raw = this.element.nativeElement.value;
    const value = this.parse(raw);
    this.invalidInput = raw.trim() !== '' && value === null;
    this.onChange(value);
    this.onValidatorChange();
  }

  @HostListener('blur')
  onBlur(): void {
    this.onTouched();
    const input = this.element.nativeElement;
    const raw = input.value;
    const value = this.parse(raw);
    this.invalidInput = raw.trim() !== '' && value === null;
    if (this.invalidInput) {
      this.onValidatorChange();
      return;
    }

    this.renderer.setProperty(input, 'value', value === null ? '' : this.format(value));
    this.onChange(value);
  }

  private parse(value: string): number | null {
    const trimmed = value.trim();
    if (!trimmed) return null;

    const normalized = trimmed.includes(',')
      ? trimmed.replace(/\./g, '').replace(',', '.')
      : trimmed;
    const number = Number(normalized);
    return Number.isFinite(number) ? number : null;
  }

  private format(value: number): string {
    return value.toLocaleString('pt-BR', {
      useGrouping: false,
      minimumFractionDigits: 2,
      maximumFractionDigits: 2,
    });
  }
}

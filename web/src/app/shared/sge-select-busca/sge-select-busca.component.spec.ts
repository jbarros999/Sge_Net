import { Component, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { OpcaoSelect, SgeSelectBuscaComponent } from './sge-select-busca.component';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule, SgeSelectBuscaComponent],
  template: `
    <sge-select-busca rotulo="Município"
                      [opcoes]="opcoes()"
                      [maxOpcoes]="2"
                      [formControl]="control" />
  `,
})
class SelectBuscaHost {
  readonly control = new FormControl<number>(2);
  readonly opcoes = signal<OpcaoSelect[]>([]);
}

describe('SgeSelectBuscaComponent', () => {
  it('syncs label when options load after initial writeValue', async () => {
    await TestBed.configureTestingModule({ imports: [SelectBuscaHost] }).compileComponents();
    const fixture = TestBed.createComponent(SelectBuscaHost);
    fixture.detectChanges();

    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    expect(input.value).toBe('');

    fixture.componentInstance.opcoes.set([
      { id: 1, descricao: 'São Paulo' },
      { id: 2, descricao: 'Campinas' },
      { id: 3, descricao: 'Ribeirão Preto' },
    ]);
    fixture.detectChanges();

    expect(input.value).toBe('Campinas');
  });

  it('filters accent-insensitively with multiple tokens, caps visible items, and handles blur', async () => {
    jasmine.clock().install();
    try {
      await TestBed.configureTestingModule({ imports: [SelectBuscaHost] }).compileComponents();
      const fixture = TestBed.createComponent(SelectBuscaHost);
      fixture.componentInstance.opcoes.set([
        { id: 1, descricao: 'São Paulo - Capital' },
        { id: 2, descricao: 'Campinas' },
        { id: 3, descricao: 'Ribeirão Preto' },
      ]);
      fixture.detectChanges();

      const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
      input.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
      input.dispatchEvent(new Event('focus'));
      jasmine.clock().tick(10);
      fixture.detectChanges();

      // maxOpcoes = 2 sobre 3 itens → 2 opções + 1 linha informativa
      const iniciais = Array.from(document.querySelectorAll('mat-option')) as HTMLElement[];
      expect(iniciais.length).toBe(3);
      expect(iniciais[2].textContent).toContain('Mostrando 2 de 3');

      input.value = 'sao cap';
      input.dispatchEvent(new Event('input'));
      fixture.detectChanges();

      const filtradas = Array.from(document.querySelectorAll('mat-option')) as HTMLElement[];
      expect(filtradas.length).toBe(1);
      expect(filtradas[0].textContent?.trim()).toBe('São Paulo - Capital');

      // Selecionar texto inválido e desfocar deve restaurar "Campinas" sem alterar o ID 2
      input.value = 'zzzz';
      input.dispatchEvent(new Event('input'));
      input.dispatchEvent(new Event('blur'));
      jasmine.clock().tick(200);
      fixture.detectChanges();

      expect(fixture.componentInstance.control.value).toBe(2);
      expect(input.value).toBe('Campinas');

      // Apagar tudo e desfocar deve limpar para valorVazio (0)
      input.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
      input.dispatchEvent(new Event('focus'));
      input.value = '';
      input.dispatchEvent(new Event('input'));
      input.dispatchEvent(new Event('blur'));
      jasmine.clock().tick(200);
      fixture.detectChanges();

      expect(fixture.componentInstance.control.value).toBe(0);
      expect(input.value).toBe('');
    } finally {
      jasmine.clock().uninstall();
    }
  });

  it('renders compact cell input without mat-form-field and filters options', async () => {
    @Component({
      standalone: true,
      imports: [ReactiveFormsModule, SgeSelectBuscaComponent],
      template: '<sge-select-busca [compacto]="true" placeholder="— produto —" [opcoes]="opcoes" [formControl]="control" />',
    })
    class CompactHost {
      readonly control = new FormControl<number>(0);
      readonly opcoes: OpcaoSelect[] = [
        { id: 10, descricao: 'Maçã Gala' },
        { id: 11, descricao: 'Pêra Rocha' },
      ];
    }

    await TestBed.configureTestingModule({ imports: [CompactHost] }).compileComponents();
    const fixture = TestBed.createComponent(CompactHost);
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('mat-form-field')).toBeNull();
    const input = fixture.nativeElement.querySelector('input.sge-sb-cel__input') as HTMLInputElement;
    input.dispatchEvent(new FocusEvent('focusin', { bubbles: true }));
    input.value = 'maca';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    const opts = Array.from(document.querySelectorAll('mat-option')) as HTMLElement[];
    expect(opts.length).toBe(1);
    expect(opts[0].textContent?.trim()).toBe('Maçã Gala');
  });
});

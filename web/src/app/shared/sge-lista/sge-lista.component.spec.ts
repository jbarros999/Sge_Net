import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { EMPTY, of } from 'rxjs';
import { SgeListaComponent } from './sge-lista.component';
import { ListaConfig } from './sge-lista.types';

describe('SgeListaComponent', () => {
  it('clears loading and preserves selection when a batch action is cancelled', async () => {
    const config: ListaConfig<{ id: number }> = {
      titulo: 'Testes',
      colunas: [{ campo: 'id', titulo: 'ID' }],
      ordenarPorPadrao: 'id',
      buscar: () => of({ itens: [{ id: 1 }], total: 1, pagina: 1, tamanho: 10, totalPaginas: 1 }),
      selecao: {
        idDe: (item) => item.id,
        acaoRotulo: 'Executar',
        executar: () => EMPTY,
      },
    };
    await TestBed.configureTestingModule({
      imports: [SgeListaComponent],
      providers: [
        { provide: MatDialog, useValue: { open: jasmine.createSpy() } },
        { provide: MatSnackBar, useValue: { open: jasmine.createSpy() } },
      ],
    }).compileComponents();

    const fixture = TestBed.createComponent(SgeListaComponent);
    fixture.componentRef.setInput('config', config);
    fixture.detectChanges();

    const lista = fixture.componentInstance;
    lista.alternar({ id: 1 }, true);
    lista.executarSelecao();

    expect(lista.carregando()).toBeFalse();
    expect(lista.selecionados().has(1)).toBeTrue();
    fixture.destroy();
  });
});

import { Component, DestroyRef, computed, effect, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Subscription } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatTooltipModule } from '@angular/material/tooltip';
import { SgeSelectBuscaComponent } from '../sge-select-busca/sge-select-busca.component';
import { SgeEnterNextDirective } from './sge-enter-next.directive';
import { SgeDecimalInputDirective } from '../sge-decimal-input.directive';
import { CampoFicha, FichaConfig, TipoCampo } from './sge-ficha.types';

/**
 * Formulário de detalhe genérico dirigido por config (objFicha do SGe), agora editável.
 * Grade de 4 colunas; combos para FKs (status/categoria/unidade/situação/fornecedor);
 * [ENTER] avança de campo (SgeEnterNextDirective). Emite (salvar) com os valores do form.
 */
@Component({
  selector: 'sge-ficha',
  imports: [
    ReactiveFormsModule, MatFormFieldModule, MatInputModule, MatCheckboxModule,
    MatButtonModule, MatIconModule, MatTooltipModule, SgeEnterNextDirective, SgeDecimalInputDirective,
    SgeSelectBuscaComponent,
  ],
  template: `
    @if (erros().length) {
      <div class="sge-ficha__erros" role="alert">
        <mat-icon>error_outline</mat-icon>
        <ul>
          @for (e of erros(); track e) { <li>{{ e }}</li> }
        </ul>
      </div>
    }

    <form class="sge-ficha" [formGroup]="form()" sgeEnterNext (submit)="$event.preventDefault()">
      @for (campo of config().campos; track campo.campo) {
        @if (campo.tipo === 'booleano') {
          <mat-checkbox class="sge-ficha__check" [formControlName]="campo.campo"
              [style.grid-column]="'span ' + (campo.largura ?? 1)">{{ campo.rotulo }}</mat-checkbox>
        } @else if (campo.tipo === 'select') {
          <sge-select-busca [formControlName]="campo.campo"
                            [rotulo]="campo.rotulo"
                            [opcoes]="opcoesDe(campo)"
                            subscriptSizing="dynamic"
                            [style.grid-column]="'span ' + (campo.largura ?? 1)" />
        } @else {
        <mat-form-field appearance="outline" subscriptSizing="dynamic"
            [style.grid-column]="'span ' + (campo.largura ?? 1)">
          <mat-label>{{ campo.rotulo }}</mat-label>

          @if (campo.tipo === 'textarea') {
            <textarea matInput [formControlName]="campo.campo" rows="2"></textarea>
          } @else if (campo.tipo === 'senha') {
            <input matInput type="password" [formControlName]="campo.campo" autocomplete="new-password" />
          } @else if (campo.tipo === 'data') {
            <input matInput type="date" [formControlName]="campo.campo" />
          } @else if (campo.tipo === 'inteiro') {
            <input matInput type="number" class="num" step="1" [formControlName]="campo.campo" />
          } @else if (ehNumerico(campo.tipo)) {
            <input matInput type="text" inputmode="decimal" class="num" sgeDecimalInput
                   [formControlName]="campo.campo" />
          } @else {
            <input matInput [formControlName]="campo.campo" autocomplete="off" />
            @if (campo.acao; as acao) {
              <button matSuffix mat-icon-button type="button" class="sge-ficha__acao-btn"
                      [matTooltip]="acao.tooltip ?? ''"
                      [disabled]="form().get(campo.campo)?.disabled" (click)="emitirAcao(campo)">
                <mat-icon>{{ acao.icone }}</mat-icon>
              </button>
            }
            @if (campo.atalho; as atalho) {
              <mat-checkbox matSuffix class="sge-ficha__atalho" [checked]="atalhoAtivo(campo)" [disabled]="somenteLeitura()"
                  (change)="alternarAtalho(campo, $event.checked)">{{ atalho.rotulo }}</mat-checkbox>
            }
          }
        </mat-form-field>
        }
      }
    </form>

    @if (mostrarAcoes()) {
      <div class="sge-ficha__acoes">
        @if (podeSalvar()) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="onSalvar()">
            <mat-icon>save</mat-icon> Salvar
          </button>
        }
        <ng-content select="[acoes]" />
      </div>
    }
  `,
  styles: [`
    .sge-ficha {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 0.75rem 1rem;
      padding: 1rem;
      background: var(--sge-surface);
      border: 1px solid var(--sge-border);
      border-radius: var(--sge-radius);
      box-shadow: var(--sge-shadow);
    }
    @media (max-width: 800px) {
      .sge-ficha { grid-template-columns: repeat(2, 1fr); }
      mat-form-field, sge-select-busca { grid-column: span 2 !important; }
    }
    input.num { text-align: right; }
    /* Checkboxes (booleanos + atalho "Isento") compactos: menor área de toque e rótulo. */
    .sge-ficha__check, .sge-ficha__atalho {
      align-self: center;
      --mdc-checkbox-state-layer-size: 28px;
      font-size: 0.85rem;
    }
    .sge-ficha__check { padding: 0.25rem 0; }
    /* "Isento" como sufixo do campo: colado, sem quebrar linha. */
    .sge-ficha__atalho { margin-left: 0.25rem; white-space: nowrap; }
    /* Botão da lupa (ação do campo): compacto, para não esticar a altura do mat-form-field. */
    .sge-ficha__acao-btn.mat-mdc-icon-button {
      --mdc-icon-button-state-layer-size: 32px;
      width: 32px; height: 32px; padding: 4px; line-height: 32px;
    }
    .sge-ficha__acao-btn.mat-mdc-icon-button .mat-icon {
      font-size: 20px; width: 20px; height: 20px; line-height: 20px;
    }
    .sge-ficha__erros {
      display: flex; align-items: flex-start; gap: 0.5rem;
      background: #fdecea; color: #b71c1c;
      border: 1px solid #f5c6cb; border-radius: 8px;
      padding: 0.75rem 1rem; margin-bottom: 1rem;
    }
    .sge-ficha__erros ul { margin: 0; padding-left: 1rem; }
    .sge-ficha__acoes {
      display: flex; gap: 0.5rem; margin-top: 1.25rem; flex-wrap: wrap;
      position: sticky;
      bottom: 0;
      z-index: 3;
      padding: 0.75rem 1rem;
      background: rgba(255, 255, 255, .96);
      border: 1px solid var(--sge-border);
      border-radius: var(--sge-radius);
      box-shadow: 0 -4px 16px rgba(16, 24, 40, .06);
    }
  `],
})
export class SgeFichaComponent {
  readonly config = input.required<FichaConfig>();
  readonly modelo = input.required<Record<string, unknown>>();
  readonly erros = input<string[]>([]);
  readonly salvando = input(false);
  /** Gating do botão Salvar (Incluir no modo novo / Alterar na edição). Default: liberado. */
  readonly podeSalvar = input(true);
  /** Mostra a barra de ações (Salvar + [acoes]). False = ficha embutida (aba/diálogo) sem botões próprios. */
  readonly mostrarAcoes = input(true);
  /** Ficha inteira só-leitura (todos os campos desabilitados) — ex.: pedido fora de "Aberto". */
  readonly somenteLeitura = input(false);

  readonly salvar = output<Record<string, unknown>>();
  /** Clique no botão de ação de um campo (ex.: buscar CNPJ). Leva o valor do campo + todos os valores atuais. */
  readonly acaoCampo = output<{ campo: string; valor: unknown; valores: Record<string, unknown> }>();

  /**
   * Form construído a partir de config + modelo. Como é um computed, o grupo já vem
   * com todos os controles quando é passado ao [formGroup] (evita o erro de
   * "cannot find control" que ocorreria montando o form num effect).
   */
  readonly form = computed(() => {
    const grupo = new FormGroup<{ [key: string]: FormControl }>({});
    const modelo = this.modelo();
    const soLeitura = this.somenteLeitura();
    for (const campo of this.config().campos) {
      // Default por tipo: booleano→false; numéricos/select→0; QUALQUER outro (texto/textarea/senha/data
      // e o caso SEM tipo, que é texto) → '' . Antes, campo sem `tipo` caía em 0 e o input de texto
      // (ex.: Nome) aparecia preenchido com "0".
      const valorPadrao =
        campo.tipo === 'booleano' ? false
        : (campo.tipo === 'numero' || campo.tipo === 'moeda' || campo.tipo === 'inteiro' || campo.tipo === 'select') ? 0
        : '';
      grupo.addControl(
        campo.campo,
        new FormControl({ value: modelo[campo.campo] ?? valorPadrao, disabled: soLeitura || campo.somenteLeitura === true }),
      );
    }
    return grupo;
  });

  /** Opções carregadas dinamicamente (selects dependentes, ex.: município por UF). Sobrepõem campo.opcoes. */
  readonly opcoesDinamicas = signal<Record<string, ItemLookup[]>>({});
  private readonly destroyRef = inject(DestroyRef);
  private assinaturas: Subscription[] = [];

  constructor() {
    // Selects dependentes: ao montar/recriar o form, religa cada campo com `dependeDe` ao seu pai.
    effect(() => {
      const grupo = this.form();
      const campos = this.config().campos;
      this.assinaturas.forEach((s) => s.unsubscribe());
      this.assinaturas = [];

      for (const campo of campos) {
        if (!campo.dependeDe || !campo.carregarOpcoes) continue;
        const pai = grupo.get(campo.dependeDe);
        if (!pai) continue;

        const carregar = (valor: unknown) => {
          if (valor == null || valor === 0 || valor === '') {
            this.opcoesDinamicas.update((m) => ({ ...m, [campo.campo]: [] }));
            return;
          }
          campo.carregarOpcoes!(valor).subscribe((ops) =>
            this.opcoesDinamicas.update((m) => ({ ...m, [campo.campo]: ops })));
        };

        carregar(pai.value); // carga inicial (edição: pai já preenchido — não reseta o filho)
        this.assinaturas.push(pai.valueChanges.subscribe((v) => {
          grupo.get(campo.campo)?.setValue(0); // troca do pai zera o filho
          carregar(v);
        }));
      }
    });
    this.destroyRef.onDestroy(() => this.assinaturas.forEach((s) => s.unsubscribe()));

    // Ao (re)montar o form, bloqueia campos com atalho já no valor fixo (ex.: empresa carregada com IE "ISENTO").
    effect(() => {
      const grupo = this.form();
      if (this.somenteLeitura()) return;
      for (const campo of this.config().campos) {
        if (campo.atalho && grupo.get(campo.campo)?.value === campo.atalho.valor) {
          grupo.get(campo.campo)?.disable({ emitEvent: false });
        }
      }
    });
  }

  /** Opções de um select: dinâmicas (cascata) sobrepõem as estáticas; [] se nenhuma. */
  opcoesDe(campo: CampoFicha): ItemLookup[] {
    return this.opcoesDinamicas()[campo.campo] ?? campo.opcoes ?? [];
  }

  onSalvar(): void {
    this.salvar.emit(this.form().getRawValue());
  }

  /** Dispara a ação de um campo (ex.: lupa do CNPJ), levando o valor do campo e o snapshot do form. */
  emitirAcao(campo: CampoFicha): void {
    const grupo = this.form();
    this.acaoCampo.emit({ campo: campo.campo, valor: grupo.get(campo.campo)?.value, valores: grupo.getRawValue() });
  }

  /** Checkbox de atalho (ex.: "Isento") marcado = campo está no valor fixo. */
  atalhoAtivo(campo: CampoFicha): boolean {
    return !!campo.atalho && this.form().get(campo.campo)?.value === campo.atalho.valor;
  }

  /** Marca → fixa o valor (ex.: "ISENTO") e bloqueia o campo; desmarca → limpa e libera. */
  alternarAtalho(campo: CampoFicha, marcado: boolean): void {
    const ctrl = this.form().get(campo.campo);
    if (!ctrl || !campo.atalho) return;
    if (marcado) { ctrl.setValue(campo.atalho.valor); ctrl.disable({ emitEvent: false }); }
    else { ctrl.enable({ emitEvent: false }); ctrl.setValue(''); }
  }

  /** Campos decimais usam o controle que exibe duas casas; inteiros usam input numérico simples. */
  ehNumerico(tipo?: TipoCampo): boolean {
    return tipo === 'numero' || tipo === 'moeda';
  }
}

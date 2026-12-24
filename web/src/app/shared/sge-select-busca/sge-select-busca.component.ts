import {
  Component,
  DestroyRef,
  ViewChild,
  computed,
  effect,
  forwardRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { MatAutocompleteModule, MatAutocompleteTrigger } from '@angular/material/autocomplete';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';

/** Opção genérica para o select pesquisável (compatível com ItemLookup). */
export interface OpcaoSelect {
  id: number | string;
  descricao: string;
}

interface OpcaoIndexada {
  opcao: OpcaoSelect;
  normalizado: string;
}

function normalizarTexto(texto: string): string {
  return texto
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .trim();
}

/**
 * Select pesquisável baseado em MatAutocomplete (zero dependências externas).
 * - Filtra em memória sem diferenciar acentos/maiúsculas e com suporte a múltiplos termos.
 * - Limita as opções renderizadas (`maxOpcoes`, padrão 100) para listas grandes (ex.: 5.564 municípios).
 * - Funciona com Reactive Forms (formControlName) e Template-Driven ([(ngModel)]).
 * - Restaura a descrição do valor selecionado se o usuário desfocar com texto inválido.
 */
@Component({
  selector: 'sge-select-busca',
  imports: [
    MatAutocompleteModule,
    MatButtonModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
  ],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SgeSelectBuscaComponent),
      multi: true,
    },
  ],
  template: `
    @if (compacto()) {
      <div class="sge-sb-cel" [class.sge-sb-cel--disabled]="desabilitadoEfetivo()">
        <input #campoInput
               type="text"
               class="sge-sb-cel__input"
               autocomplete="off"
               [placeholder]="placeholder()"
               [value]="texto()"
               [disabled]="desabilitadoEfetivo()"
               [matAutocomplete]="auto"
               (focus)="aoFocar(campoInput)"
               (input)="aoDigitar($any($event.target).value)"
               (blur)="aoDesfocar()" />
        @if (permitirLimpar() && temValorSelecionado() && !desabilitadoEfetivo()) {
          <button type="button" tabindex="-1" class="sge-sb-cel__btn"
                  aria-label="Limpar seleção"
                  (mousedown)="$event.preventDefault()"
                  (click)="limpar(campoInput)">
            <mat-icon>close</mat-icon>
          </button>
        }
        <button type="button" tabindex="-1" class="sge-sb-cel__btn"
                aria-label="Abrir lista"
                [disabled]="desabilitadoEfetivo()"
                (mousedown)="$event.preventDefault()"
                (click)="alternarPainel(campoInput)">
          <mat-icon>arrow_drop_down</mat-icon>
        </button>
      </div>
    } @else {
      <mat-form-field class="sge-sb__field" appearance="outline" [subscriptSizing]="subscriptSizing()">
        @if (rotulo()) {
          <mat-label>{{ rotulo() }}</mat-label>
        }
        @if (prefixIcon()) {
          <mat-icon matPrefix>{{ prefixIcon() }}</mat-icon>
        }
        <input #campoInput
               matInput
               type="text"
               autocomplete="off"
               [placeholder]="placeholder()"
               [value]="texto()"
               [disabled]="desabilitadoEfetivo()"
               [matAutocomplete]="auto"
               (focus)="aoFocar(campoInput)"
               (input)="aoDigitar($any($event.target).value)"
               (blur)="aoDesfocar()" />
        @if (permitirLimpar() && temValorSelecionado() && !desabilitadoEfetivo()) {
          <button matSuffix
                  mat-icon-button
                  type="button"
                  tabindex="-1"
                  class="sge-sb__btn"
                  aria-label="Limpar seleção"
                  (mousedown)="$event.preventDefault()"
                  (click)="limpar(campoInput)">
            <mat-icon>close</mat-icon>
          </button>
        }
        <button matSuffix
                mat-icon-button
                type="button"
                tabindex="-1"
                class="sge-sb__btn"
                aria-label="Abrir lista"
                [disabled]="desabilitadoEfetivo()"
                (mousedown)="$event.preventDefault()"
                (click)="alternarPainel(campoInput)">
          <mat-icon>arrow_drop_down</mat-icon>
        </button>
      </mat-form-field>
    }

    <mat-autocomplete #auto="matAutocomplete"
                      autoActiveFirstOption
                      [panelWidth]="'auto'"
                      [displayWith]="exibirOpcao"
                      (optionSelected)="aoSelecionar($event.option.value)">
      @for (op of opcoesVisiveis(); track op.id) {
        <mat-option [value]="op">{{ op.descricao }}</mat-option>
      } @empty {
        <mat-option disabled>{{ vazioTexto() }}</mat-option>
      }
      @if (totalFiltradas() > maxOpcoes()) {
        <mat-option disabled class="sge-sb__info">
          Mostrando {{ maxOpcoes() }} de {{ totalFiltradas() }} — digite para refinar
        </mat-option>
      }
    </mat-autocomplete>
  `,
  styles: [`
    :host {
      display: block;
      min-width: 0;
    }
    .sge-sb__field {
      width: 100%;
    }
    .sge-sb__btn.mat-mdc-icon-button {
      --mdc-icon-button-state-layer-size: 30px;
      width: 30px;
      height: 30px;
      padding: 3px;
      line-height: 30px;
    }
    .sge-sb__btn.mat-mdc-icon-button .mat-icon {
      font-size: 18px;
      width: 18px;
      height: 18px;
      line-height: 18px;
    }
    .sge-sb__info {
      font-size: 0.78rem;
      font-style: italic;
    }
    .sge-sb-cel {
      display: flex;
      align-items: center;
      width: 100%;
      background: #fff;
      border: 1px solid #cfd2e0;
      border-radius: 4px;
      padding: 1px 2px 1px 5px;
      box-sizing: border-box;
    }
    .sge-sb-cel:focus-within {
      outline: 2px solid var(--sge-brand, #283593);
      outline-offset: -1px;
    }
    .sge-sb-cel--disabled {
      background: #f5f5f5;
      color: rgba(0, 0, 0, 0.38);
    }
    .sge-sb-cel__input {
      flex: 1 1 auto;
      min-width: 0;
      width: 100%;
      border: 0;
      outline: none;
      background: transparent;
      font: inherit;
      padding: 2px 0;
      color: inherit;
    }
    .sge-sb-cel__btn {
      flex: 0 0 auto;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      width: 20px;
      height: 20px;
      border: 0;
      padding: 0;
      background: transparent;
      color: rgba(0, 0, 0, 0.54);
      cursor: pointer;
    }
    .sge-sb-cel__btn:disabled {
      cursor: default;
      opacity: 0.38;
    }
    .sge-sb-cel__btn .mat-icon {
      font-size: 16px;
      width: 16px;
      height: 16px;
      line-height: 16px;
    }
  `],
})
export class SgeSelectBuscaComponent implements ControlValueAccessor {
  readonly rotulo = input('');
  readonly opcoes = input<ReadonlyArray<OpcaoSelect>>([]);
  readonly placeholder = input('');
  readonly subscriptSizing = input<'fixed' | 'dynamic'>('fixed');
  readonly valorVazio = input<number | string | null>(0);
  readonly permitirLimpar = input(true);
  readonly disabled = input(false);
  readonly prefixIcon = input<string | null>(null);
  readonly maxOpcoes = input(100);
  readonly vazioTexto = input('Nenhum item encontrado.');
  /** Modo compacto para células de tabela/grade (sem mat-form-field outline). */
  readonly compacto = input(false);

  @ViewChild(MatAutocompleteTrigger) private trigger?: MatAutocompleteTrigger;

  private readonly destroyRef = inject(DestroyRef);
  private blurTimer: ReturnType<typeof setTimeout> | null = null;
  private onChange: (valor: number | string | null) => void = () => {};
  private onTouched: () => void = () => {};

  private readonly desabilitadoCva = signal(false);
  protected readonly desabilitadoEfetivo = computed(() => this.disabled() || this.desabilitadoCva());

  private readonly valorInterno = signal<number | string | null>(null);
  protected readonly texto = signal('');
  private readonly termoBusca = signal('');
  private readonly filtrando = signal(false);
  private readonly emFoco = signal(false);

  private readonly opcoesIndexadas = computed<OpcaoIndexada[]>(() =>
    this.opcoes().map((opcao) => ({
      opcao,
      normalizado: normalizarTexto(opcao.descricao ?? ''),
    })),
  );

  private readonly opcoesFiltradas = computed<OpcaoSelect[]>(() => {
    const indexadas = this.opcoesIndexadas();
    if (!this.filtrando()) return indexadas.map((i) => i.opcao);

    const termo = normalizarTexto(this.termoBusca());
    if (!termo) return indexadas.map((i) => i.opcao);

    const tokens = termo.split(/\s+/).filter(Boolean);
    return indexadas
      .filter((item) => tokens.every((t) => item.normalizado.includes(t)))
      .map((item) => item.opcao);
  });

  protected readonly totalFiltradas = computed(() => this.opcoesFiltradas().length);
  protected readonly opcoesVisiveis = computed(() => this.opcoesFiltradas().slice(0, this.maxOpcoes()));

  protected readonly temValorSelecionado = computed(() => {
    const v = this.valorInterno();
    const vazio = this.valorVazio();
    return v !== null && v !== undefined && v !== '' && v !== vazio;
  });

  constructor() {
    // Mantém o texto sincronizado quando `opcoes()` chega depois do `writeValue()` (ex.: carga assíncrona / cascata).
    effect(() => {
      const lista = this.opcoes();
      const atual = this.valorInterno();
      if (this.emFoco()) return;
      this.texto.set(this.resolverDescricao(atual, lista));
    });

    this.destroyRef.onDestroy(() => {
      if (this.blurTimer) clearTimeout(this.blurTimer);
    });
  }

  writeValue(valor: number | string | null | undefined): void {
    const normalizado = valor === undefined ? null : valor;
    this.valorInterno.set(normalizado);
    if (!this.emFoco()) {
      this.texto.set(this.resolverDescricao(normalizado, this.opcoes()));
    }
  }

  registerOnChange(fn: (valor: number | string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(isDisabled: boolean): void {
    this.desabilitadoCva.set(isDisabled);
  }

  protected readonly exibirOpcao = (op: OpcaoSelect | string | null): string =>
    typeof op === 'string' ? op : (op?.descricao ?? '');

  protected aoFocar(input: HTMLInputElement): void {
    if (this.blurTimer) {
      clearTimeout(this.blurTimer);
      this.blurTimer = null;
    }
    this.emFoco.set(true);
    this.filtrando.set(false);
    this.termoBusca.set('');
    // Seleciona o texto atual para que digitar substitua imediatamente a busca.
    queueMicrotask(() => {
      if (document.activeElement === input) input.select();
    });
  }

  protected aoDigitar(valor: string): void {
    this.texto.set(valor);
    this.termoBusca.set(valor);
    this.filtrando.set(true);
  }

  protected aoSelecionar(opcao: OpcaoSelect): void {
    if (this.blurTimer) {
      clearTimeout(this.blurTimer);
      this.blurTimer = null;
    }
    this.valorInterno.set(opcao.id);
    this.texto.set(opcao.descricao);
    this.termoBusca.set('');
    this.filtrando.set(false);
    this.onChange(opcao.id);
    this.onTouched();
  }

  protected aoDesfocar(): void {
    if (this.blurTimer) clearTimeout(this.blurTimer);
    // Aguarda eventual click/selection na lista antes de restaurar ou limpar o valor.
    this.blurTimer = setTimeout(() => {
      this.blurTimer = null;
      this.emFoco.set(false);
      this.filtrando.set(false);
      this.termoBusca.set('');

      const digitado = this.texto().trim();
      if (digitado === '') {
        const vazio = this.valorVazio();
        if (this.valorInterno() !== vazio) {
          this.valorInterno.set(vazio);
          this.onChange(vazio);
        }
        this.texto.set('');
      } else {
        this.texto.set(this.resolverDescricao(this.valorInterno(), this.opcoes()));
      }
      this.onTouched();
    }, 150);
  }

  protected limpar(input: HTMLInputElement): void {
    if (this.blurTimer) {
      clearTimeout(this.blurTimer);
      this.blurTimer = null;
    }
    const vazio = this.valorVazio();
    this.valorInterno.set(vazio);
    this.texto.set('');
    this.termoBusca.set('');
    this.filtrando.set(false);
    this.onChange(vazio);
    this.onTouched();
    input.focus();
  }

  protected alternarPainel(input: HTMLInputElement): void {
    if (this.desabilitadoEfetivo()) return;
    if (this.trigger?.panelOpen) {
      this.trigger.closePanel();
    } else {
      input.focus();
      this.filtrando.set(false);
      this.termoBusca.set('');
      this.trigger?.openPanel();
    }
  }

  private resolverDescricao(valor: number | string | null, lista: ReadonlyArray<OpcaoSelect>): string {
    if (valor === null || valor === undefined || valor === '' || valor === this.valorVazio()) {
      return '';
    }
    const encontrada = lista.find((o) => o.id === valor || String(o.id) === String(valor));
    return encontrada?.descricao ?? '';
  }
}

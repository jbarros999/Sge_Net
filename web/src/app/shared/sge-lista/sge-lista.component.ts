import { Component, computed, DestroyRef, inject, input, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatSortModule, Sort } from '@angular/material/sort';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { debounceTime, distinctUntilChanged } from 'rxjs';
import { ConfirmDialogComponent } from '../confirm-dialog/confirm-dialog.component';
import { SgePageHeaderComponent } from '../sge-page-header/sge-page-header.component';
import { ColunaLista, ListaConfig, TipoColuna } from './sge-lista.types';

/**
 * Grade de consulta genérica dirigida por config (objLista / frmFiltroPadrao do SGe).
 * Busca incremental (debounce), ordenação e paginação server-side. Uma instância
 * serve qualquer entidade — basta passar [config].
 */
@Component({
  selector: 'sge-lista',
  imports: [
    ReactiveFormsModule, MatTableModule, MatPaginatorModule, MatSortModule,
    MatFormFieldModule, MatInputModule, MatIconModule, MatButtonModule, MatProgressBarModule,
    MatTooltipModule, MatDialogModule, MatCheckboxModule, SgePageHeaderComponent,
  ],
  template: `
    <sge-page-header [titulo]="config().titulo" [icone]="config().icone ?? ''">
      @if (config().aoNovo) {
        <button mat-flat-button class="sge-btn-brand" (click)="config().aoNovo!()">
          <mat-icon>add</mat-icon> Novo
        </button>
      }
    </sge-page-header>

    <section class="sge-lista">
      <header class="sge-lista__topo">
        <mat-form-field appearance="outline" subscriptSizing="dynamic" class="sge-lista__busca">
          <mat-label>{{ config().placeholderBusca ?? 'Buscar' }}</mat-label>
          <mat-icon matPrefix>search</mat-icon>
          <input matInput [formControl]="busca" autocomplete="off" />
          @if (busca.value) {
            <button matSuffix mat-icon-button aria-label="Limpar" (click)="limparBusca()">
              <mat-icon>close</mat-icon>
            </button>
          }
        </mat-form-field>
        @if (!carregando()) {
          <span class="sge-lista__total">{{ total() }} {{ total() === 1 ? 'registro' : 'registros' }}</span>
        }
        @if (config().selecao; as sel) {
          <button mat-flat-button class="sge-btn-brand" [disabled]="selecionados().size === 0 || carregando()"
                  (click)="executarSelecao()">
            <mat-icon>{{ sel.acaoIcone ?? 'playlist_add_check' }}</mat-icon> {{ sel.acaoRotulo }} ({{ selecionados().size }})
          </button>
        }
        <span class="sge-lista__sep"></span>
        @if (config().comFiltroColuna && temFiltroAtivo()) {
          <button mat-button class="sge-lista__util" (click)="limparFiltros()">
            <mat-icon>filter_alt_off</mat-icon> Limpar filtros
          </button>
        }
        <button mat-button class="sge-lista__util" matTooltip="Exportar CSV (Excel)" (click)="exportarCsv()">
          <mat-icon>download</mat-icon> CSV
        </button>
        <button mat-button class="sge-lista__util" matTooltip="Imprimir / PDF" (click)="imprimir()">
          <mat-icon>print</mat-icon> Imprimir
        </button>
      </header>

      <div class="sge-lista__tabela">
        @if (carregando()) {
          <mat-progress-bar mode="indeterminate" />
        }
        <table mat-table [dataSource]="itens()" matSort
               [matSortActive]="sortAtivo()" [matSortDirection]="config().descendentePadrao ? 'desc' : 'asc'"
               (matSortChange)="ordenar($event)">
          @for (col of config().colunas; track col.campo) {
            <ng-container [matColumnDef]="col.campo">
              <th mat-header-cell *matHeaderCellDef mat-sort-header [disabled]="col.ordenavel === false"
                  [class.num]="alinhaDireita(col)">
                {{ col.titulo }}
              </th>
              <td mat-cell *matCellDef="let row" [class.num]="alinhaDireita(col)">
                @if (ehStatus(col) && row[col.campo]) {
                  <span class="sge-badge" [class]="classeStatus(row[col.campo])">
                    {{ formatar(row[col.campo], col.tipo) }}
                  </span>
                } @else {
                  {{ formatar(row[col.campo], col.tipo) }}
                }
              </td>
            </ng-container>
          }
          <!-- Células de filtro por coluna (FilterBar): 2ª linha de header. -->
          @if (config().comFiltroColuna) {
            @for (col of config().colunas; track col.campo) {
              <ng-container [matColumnDef]="col.campo + '__f'">
                <th mat-header-cell *matHeaderCellDef class="sge-lista__filtro-cell">
                  @if (col.filtravel) {
                    <mat-form-field appearance="outline" subscriptSizing="dynamic" class="sge-lista__filtro">
                      <input matInput [formControl]="filtroControl(col.campo)" autocomplete="off" placeholder="filtrar…" />
                    </mat-form-field>
                  }
                </th>
              </ng-container>
            }
            <ng-container matColumnDef="__acoes__f">
              <th mat-header-cell *matHeaderCellDef class="acoes-col"></th>
            </ng-container>
          }

          @if (config().selecao) {
            <ng-container matColumnDef="__sel">
              <th mat-header-cell *matHeaderCellDef class="sel-col">
                <mat-checkbox [checked]="todasSelecionadas()" [indeterminate]="parcialSelecao()"
                              (change)="alternarTodas($event.checked)"></mat-checkbox>
              </th>
              <td mat-cell *matCellDef="let row" class="sel-col" (click)="$event.stopPropagation()">
                @if (selecionavel(row)) {
                  <mat-checkbox [checked]="estaSelecionado(row)" (change)="alternar(row, $event.checked)"></mat-checkbox>
                }
              </td>
            </ng-container>
            @if (config().comFiltroColuna) {
              <ng-container matColumnDef="__sel__f">
                <th mat-header-cell *matHeaderCellDef class="sel-col"></th>
              </ng-container>
            }
          }

          @if (config().aoInativar) {
            <ng-container matColumnDef="__acoes">
              <th mat-header-cell *matHeaderCellDef class="acoes-col"></th>
              <td mat-cell *matCellDef="let row" class="acoes-col" (click)="$event.stopPropagation()">
                <button mat-icon-button color="warn" matTooltip="Inativar" aria-label="Inativar"
                        (click)="inativar(row, $event)">
                  <mat-icon>block</mat-icon>
                </button>
              </td>
            </ng-container>
          }

          <tr mat-header-row *matHeaderRowDef="colunasExibidas()"></tr>
          @if (config().comFiltroColuna) {
            <tr mat-header-row *matHeaderRowDef="colunasFiltro()" class="sge-lista__filtro-row"></tr>
          }
          <tr mat-row *matRowDef="let row; columns: colunasExibidas()"
              class="sge-lista__linha"
              [class.sge-lista__linha--riscada]="row['riscado']"
              (click)="selecionar(row)"></tr>
        </table>

        @if (!carregando() && itens().length === 0) {
          <p class="sge-lista__vazio">Nenhum registro encontrado.</p>
        }
      </div>

      <mat-paginator
        [length]="total()"
        [pageSize]="tamanho()"
        [pageIndex]="pagina() - 1"
        [pageSizeOptions]="[10, 25, 50, 100]"
        showFirstLastButtons
        (page)="paginar($event)" />
    </section>
  `,
  styles: [`
    .sge-lista { display: flex; flex-direction: column; gap: 0.75rem; margin-top: 1rem; }
    .sge-lista__topo { display: flex; align-items: center; gap: .5rem; flex-wrap: wrap; }
    .sge-lista__sep { flex: 1 1 auto; }
    .sge-lista__titulo { margin: 0; font-weight: 500; }
    .sge-lista__busca { width: min(360px, 100%); }
    .sge-lista__total { font-size: .8rem; font-weight: 500; color: var(--sge-text-muted); font-variant-numeric: tabular-nums; padding-left: .25rem; }
    .sge-lista__util { color: var(--sge-text-secondary); }
    .sge-lista__tabela { position: relative; overflow: auto; background: var(--sge-surface); border: 1px solid var(--sge-border); border-radius: var(--sge-radius); box-shadow: var(--sge-shadow); }
    table { width: 100%; }

    /* === Densidade estilo DataTables: linhas compactas, zebra sutil, cabeçalho limpo === */
    .mat-mdc-header-row { min-height: 38px; height: 38px; background: var(--sge-table-head); }
    .mat-mdc-row { min-height: 38px; height: 38px; }
    .mat-mdc-header-cell, .mat-mdc-cell { padding: 4px 12px; font-size: .84rem; border-bottom-color: var(--sge-border-subtle); }
    .mat-mdc-header-cell { font-size: .74rem; font-weight: 600; letter-spacing: .02em; color: var(--sge-text-secondary); }
    .sge-lista__linha:nth-child(even) { background: var(--sge-zebra); }
    .sge-lista__linha { cursor: pointer; transition: background-color 120ms ease; }
    .sge-lista__linha:hover { background: var(--sge-hover); }
    .sge-lista__linha--riscada td { text-decoration: line-through; opacity: .55; }
    .num { text-align: right; font-variant-numeric: tabular-nums; }
    td.num, th.num { padding-right: 1.5rem; }
    .sel-col { width: 44px; text-align: center; padding: 0 4px; }
    .acoes-col { width: 48px; text-align: center; padding: 0 4px; }
    .acoes-col .mat-mdc-icon-button { width: 32px; height: 32px; padding: 4px; --mdc-icon-button-state-layer-size: 32px; }
    .acoes-col .mat-mdc-icon-button .mat-icon { font-size: 19px; width: 19px; height: 19px; }
    .sge-lista__filtro-cell { padding: 2px 8px 6px; vertical-align: top; }
    .sge-lista__filtro { width: 100%; font-size: .83rem; }
    .sge-lista__filtro-row th { border-bottom: 1px solid var(--sge-border); }
    .sge-lista__vazio { padding: 2rem; text-align: center; color: var(--sge-text-muted); }
    mat-progress-bar { position: absolute; top: 0; left: 0; right: 0; z-index: 1; }
  `],
})
export class SgeListaComponent implements OnInit {
  /** Config da entidade. `any` no genérico para simplificar o template dinâmico. */
  readonly config = input.required<ListaConfig<any>>();

  private readonly destroyRef = inject(DestroyRef);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);

  readonly busca = new FormControl('', { nonNullable: true });
  readonly itens = signal<Record<string, unknown>[]>([]);
  readonly total = signal(0);
  readonly pagina = signal(1);
  readonly tamanho = signal(50);
  readonly carregando = signal(false);

  private ordenarPor = '';
  private descendente = false;

  /** Controles da linha de filtro por coluna, keyed por campo. */
  private readonly filtroControls = new Map<string, FormControl<string>>();

  readonly colunasExibidas = computed(() => {
    let cols = this.config().colunas.map((c) => c.campo);
    if (this.config().selecao) cols = ['__sel', ...cols];
    return this.config().aoInativar ? [...cols, '__acoes'] : cols;
  });

  /** Coluna (campo) inicialmente ordenada — mapeia `ordenarPorPadrao` (chave da API) de volta ao campo. */
  readonly sortAtivo = computed(() => {
    const chave = this.config().ordenarPorPadrao;
    const col = this.config().colunas.find((c) => (c.chaveOrdenacao ?? c.campo) === chave);
    return col?.campo ?? chave;
  });

  /** Ids das células de filtro (sufixo __f), na mesma ordem das colunas exibidas. */
  readonly colunasFiltro = computed(() => {
    let cols = this.config().colunas.map((c) => c.campo + '__f');
    if (this.config().selecao) cols = ['__sel__f', ...cols];
    return this.config().aoInativar ? [...cols, '__acoes__f'] : cols;
  });

  // --- Seleção em lote ---
  readonly selecionados = signal<Set<number>>(new Set());

  selecionavel(row: Record<string, unknown>): boolean {
    const s = this.config().selecao;
    return !!s && (s.habilitada?.(row) ?? true);
  }
  estaSelecionado(row: Record<string, unknown>): boolean {
    const s = this.config().selecao;
    return !!s && this.selecionados().has(s.idDe(row));
  }
  private idsSelecionaveis(): number[] {
    const s = this.config().selecao;
    if (!s) return [];
    return this.itens().filter((r) => this.selecionavel(r)).map((r) => s.idDe(r));
  }
  todasSelecionadas(): boolean {
    const ids = this.idsSelecionaveis();
    return ids.length > 0 && ids.every((id) => this.selecionados().has(id));
  }
  parcialSelecao(): boolean {
    return this.selecionados().size > 0 && !this.todasSelecionadas();
  }
  alternar(row: Record<string, unknown>, marcado: boolean): void {
    const s = this.config().selecao;
    if (!s) return;
    const set = new Set(this.selecionados());
    const id = s.idDe(row);
    if (marcado) set.add(id); else set.delete(id);
    this.selecionados.set(set);
  }
  alternarTodas(marcado: boolean): void {
    const set = new Set(this.selecionados());
    for (const id of this.idsSelecionaveis()) { if (marcado) set.add(id); else set.delete(id); }
    this.selecionados.set(set);
  }
  executarSelecao(): void {
    const s = this.config().selecao;
    const ids = [...this.selecionados()];
    if (!s || ids.length === 0) return;
    this.carregando.set(true);
    let emitiu = false;
    s.executar(ids).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { emitiu = true; this.selecionados.set(new Set()); this.carregar(); },
      error: () => { this.carregando.set(false); this.snack.open('Não foi possível executar a ação em lote.', 'OK', { duration: 4000 }); },
      complete: () => { if (!emitiu) this.carregando.set(false); },
    });
  }

  ngOnInit(): void {
    const cfg = this.config();
    this.ordenarPor = cfg.ordenarPorPadrao;
    this.descendente = cfg.descendentePadrao ?? false;
    this.tamanho.set(cfg.tamanhoPagina ?? 50);

    this.busca.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.pagina.set(1);
        this.carregar();
      });

    // Filtro por coluna (FilterBar): um controle por coluna filtrável.
    if (cfg.comFiltroColuna) {
      for (const col of cfg.colunas) {
        if (!col.filtravel) continue;
        const ctrl = new FormControl('', { nonNullable: true });
        this.filtroControls.set(col.campo, ctrl);
        ctrl.valueChanges
          .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef))
          .subscribe(() => { this.pagina.set(1); this.carregar(); });
      }
    }

    this.carregar();
  }

  filtroControl(campo: string): FormControl<string> {
    return this.filtroControls.get(campo)!;
  }

  temFiltroAtivo(): boolean {
    for (const c of this.filtroControls.values()) if (c.value.trim()) return true;
    return false;
  }

  limparFiltros(): void {
    for (const c of this.filtroControls.values()) c.setValue('', { emitEvent: false });
    this.pagina.set(1);
    this.carregar();
  }

  /** Monta o dicionário de filtros (chaveFiltro → texto) só com os não-vazios. */
  private montarFiltros(): Record<string, string> {
    const filtros: Record<string, string> = {};
    for (const col of this.config().colunas) {
      const ctrl = this.filtroControls.get(col.campo);
      const val = ctrl?.value.trim();
      if (val) filtros[col.chaveFiltro ?? col.chaveOrdenacao ?? col.campo] = val;
    }
    return filtros;
  }

  ordenar(sort: Sort): void {
    if (!sort.direction) {
      this.ordenarPor = this.config().ordenarPorPadrao;
      this.descendente = this.config().descendentePadrao ?? false;
    } else {
      const col = this.config().colunas.find((c) => c.campo === sort.active);
      this.ordenarPor = col?.chaveOrdenacao ?? sort.active;
      this.descendente = sort.direction === 'desc';
    }
    this.pagina.set(1);
    this.carregar();
  }

  paginar(e: PageEvent): void {
    this.tamanho.set(e.pageSize);
    this.pagina.set(e.pageIndex + 1);
    this.carregar();
  }

  selecionar(row: Record<string, unknown>): void {
    this.config().aoSelecionar?.(row);
  }

  /** Abre o modal de confirmação e, se confirmado, inativa a linha (soft-delete) e recarrega. */
  inativar(row: Record<string, unknown>, ev: MouseEvent): void {
    ev.stopPropagation();
    const acao = this.config().aoInativar;
    if (!acao) return;

    this.dialog
      .open(ConfirmDialogComponent, {
        data: {
          titulo: 'Confirmar inativação',
          mensagem: 'O registro será inativado (não excluído), seguindo a convenção do SGe. Confirma?',
          confirmar: 'Inativar',
          icone: 'block',
        },
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmado) => {
        if (!confirmado) return;
        acao(row).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
          next: () => {
            this.snack.open('Registro inativado.', 'OK', { duration: 3000 });
            this.carregar();
          },
          error: () => this.snack.open('Não foi possível inativar.', 'OK', { duration: 4000 }),
        });
      });
  }

  /**
   * Cor do texto da linha (vinda do status). No SGe a cor era texto sobre fundo colorido;
   * aqui o fundo é branco, então cores claras (amarelo, branco, tons pastel) ficariam
   * ilegíveis → caem na cor padrão escura. Só aplica cores escuras o suficiente (contraste).
   */
  corLinha(row: Record<string, unknown>): string | null {
    const cor = row['cor'];
    if (typeof cor !== 'string' || !/^#[0-9a-f]{6}$/i.test(cor)) return null;
    const r = parseInt(cor.slice(1, 3), 16);
    const g = parseInt(cor.slice(3, 5), 16);
    const b = parseInt(cor.slice(5, 7), 16);
    const luminancia = (0.2126 * r + 0.7152 * g + 0.0722 * b) / 255;
    return luminancia > 0.6 ? null : cor; // clara demais p/ fundo branco → cor padrão
  }

  limparBusca(): void {
    this.busca.setValue('');
  }

  /** Busca a base inteira (até 5000 linhas) com o filtro atual e entrega ao callback (export/impressão). */
  private buscarTudo(cb: (itens: Record<string, unknown>[]) => void): void {
    this.carregando.set(true);
    this.config()
      .buscar({
        termo: this.busca.value, ordenarPor: this.ordenarPor, descendente: this.descendente,
        pagina: 1, tamanho: 5000,
        filtros: this.config().comFiltroColuna ? this.montarFiltros() : undefined,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => { this.carregando.set(false); cb(res.itens as Record<string, unknown>[]); },
        error: () => this.carregando.set(false),
      });
  }

  /** Exporta a lista (com o filtro atual) em CSV separado por ';' (abre no Excel pt-BR, com BOM UTF-8). */
  exportarCsv(): void {
    this.buscarTudo((itens) => {
      const cols = this.config().colunas;
      const esc = (v: unknown) => `"${String(v ?? '').replace(/"/g, '""')}"`;
      const cabec = cols.map((c) => esc(c.titulo)).join(';');
      const linhas = itens.map((row) => cols.map((c) => esc(this.formatar(row[c.campo], c.tipo))).join(';'));
      const csv = '﻿' + [cabec, ...linhas].join('\r\n');
      const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }));
      const a = document.createElement('a');
      a.href = url;
      a.download = `${this.config().titulo}.csv`;
      a.click();
      URL.revokeObjectURL(url);
    });
  }

  /** Abre uma página limpa (cabeçalho + tabela) e dispara a impressão do navegador (Ctrl+P → PDF). */
  imprimir(): void {
    this.buscarTudo((itens) => {
      const cols = this.config().colunas;
      const al = (c: ColunaLista<unknown>) => (this.alinhaDireita(c) ? 'right' : 'left');
      const esc = (v: unknown) => String(v ?? '').replace(/[<>&]/g, (m) => ({ '<': '&lt;', '>': '&gt;', '&': '&amp;' }[m]!));
      const cabec = cols.map((c) => `<th style="text-align:${al(c)}">${esc(c.titulo)}</th>`).join('');
      const linhas = itens.map((row) =>
        '<tr>' + cols.map((c) => `<td style="text-align:${al(c)}">${esc(this.formatar(row[c.campo], c.tipo))}</td>`).join('') + '</tr>').join('');
      const html = `<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>${esc(this.config().titulo)}</title>
        <style>body{font-family:Arial,Helvetica,sans-serif;font-size:12px;margin:18px;color:#222}
        h2{color:#283593;margin:0 0 .2rem} .meta{color:#666;margin:0 0 .8rem;font-size:11px}
        table{width:100%;border-collapse:collapse} th,td{border-bottom:1px solid #ddd;padding:3px 8px}
        thead th{background:#eef0f8;color:#283593} tbody tr:nth-child(even){background:#f6f7fb}</style></head>
        <body><h2>${esc(this.config().titulo)}</h2>
        <p class="meta">${itens.length} registro(s) — ${new Date().toLocaleString('pt-BR')}</p>
        <table><thead><tr>${cabec}</tr></thead><tbody>${linhas}</tbody></table>
        <script>window.onload=function(){window.print()}<\/script></body></html>`;
      const w = window.open('', '_blank');
      if (w) { w.document.write(html); w.document.close(); }
    });
  }

  ehStatus(col: ColunaLista<unknown>): boolean {
    return col.campo === 'statusDescricao' || col.chaveOrdenacao === 'status';
  }

  classeStatus(valor: unknown): string {
    const s = String(valor ?? '')
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .toLowerCase();
    if (/ativo|quitad|baixad|faturad|confirmad|aprovad|recebid|pago/.test(s)) return 'sge-badge--ativo';
    if (/cancelad|excluid|protest|inadimpl|estorn|recusad|rejeit|bloque/.test(s)) return 'sge-badge--cancelado';
    if (/pendent|abert|parcial|aguard|rascunh|restric/.test(s)) return 'sge-badge--pendente';
    if (/inativ|suspens|ferias|licenc/.test(s)) return 'sge-badge--inativo';
    return 'sge-badge--info';
  }

  alinhaDireita(col: ColunaLista<unknown>): boolean {
    return col.tipo === 'numero' || col.tipo === 'moeda' || col.tipo === 'inteiro';
  }

  formatar(valor: unknown, tipo?: TipoColuna): string {
    if (valor === null || valor === undefined) {
      return '';
    }
    switch (tipo) {
      case 'moeda':
        return Number(valor).toLocaleString('pt-BR', {
          style: 'currency', currency: 'BRL', minimumFractionDigits: 2, maximumFractionDigits: 2,
        });
      case 'numero':
        return Number(valor).toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
      case 'inteiro':
        return Number(valor).toLocaleString('pt-BR', { maximumFractionDigits: 0 });
      case 'data': {
        const seg = Number(valor);
        return seg > 0 ? new Date(seg * 1000).toLocaleDateString('pt-BR') : '';
      }
      default:
        if (typeof valor === 'number' && !Number.isInteger(valor)) {
          return valor.toLocaleString('pt-BR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        }
        return String(valor);
    }
  }

  private carregar(): void {
    this.carregando.set(true);
    this.selecionados.set(new Set()); // nova página/filtro/refresh → zera a seleção
    this.config()
      .buscar({
        termo: this.busca.value,
        ordenarPor: this.ordenarPor,
        descendente: this.descendente,
        pagina: this.pagina(),
        tamanho: this.tamanho(),
        filtros: this.config().comFiltroColuna ? this.montarFiltros() : undefined,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.itens.set(res.itens as Record<string, unknown>[]);
          this.total.set(res.total);
          this.carregando.set(false);
        },
        error: () => {
          this.itens.set([]);
          this.total.set(0);
          this.carregando.set(false);
        },
      });
  }
}

import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatDialog } from '@angular/material/dialog';
import { NotaReferenciadaDialogComponent } from './nota-referenciada-dialog.component';
import { Nota } from '../../core/models/nota';
import { AuthService } from '../../core/auth.service';
import { NotasService } from '../../core/notas.service';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/** Ficha (visualização) de uma Nota Fiscal: cabeçalho + itens + totais + cancelar. */
@Component({
  selector: 'app-nota-ficha',
  imports: [
    RouterLink, CurrencyPipe, DecimalPipe, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header titulo="Nota Fiscal" icone="description">
      <a mat-icon-button routerLink="/notas" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="nf">
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }
      @if (nota(); as n) {
        <div class="nf__cab">
          <span>Nº <b>{{ n.numero }}</b></span>
          <span>Série {{ n.serie }} / Modelo {{ n.modelo }}</span>
          <span>{{ n.correntistaNome || n.clienteNome }}</span>
          <span>CFOP {{ n.cfop }}</span>
          <span>Emissão {{ formatarData(n.dataEmissao) }}</span>
          <span class="nf__status" [class.nf__cancel]="n.cancelada" [class.nf__ok]="n.autorizada">{{ n.statusDescricao }}</span>
        </div>

        @if (n.chaveAcesso || n.autorizada) {
          <div class="nf__nfe">
            <div><span class="nf__lbl">Chave de acesso</span><b class="nf__chave">{{ formatarChave(n.chaveAcesso) }}</b></div>
            @if (n.protocolo) { <div><span class="nf__lbl">Protocolo</span><b>{{ n.protocolo }}</b></div> }
          </div>
        }

        <table class="nf__tab">
          <thead><tr>
            <th>Cód</th><th>Produto</th><th class="r">Qtd</th><th class="r">Preço</th><th class="r">Total</th>
            <th class="r">ICMS</th><th class="r">ST</th><th class="r">IPI</th><th class="r">PIS</th><th class="r">COFINS</th>
          </tr></thead>
          <tbody>
            @for (it of n.itens; track $index) {
              <tr>
                <td>{{ it.codigo }}</td><td>{{ it.descricao }}</td>
                <td class="r">{{ it.quantidade | number:'1.2-2' }}</td><td class="r">{{ it.precoUnitario | currency:'BRL' }}</td>
                <td class="r">{{ it.totalProduto | currency:'BRL' }}</td>
                <td class="r">{{ it.icmsValor | currency:'BRL' }}</td><td class="r">{{ it.icmsValorSt | currency:'BRL' }}</td>
                <td class="r">{{ it.ipiValor | currency:'BRL' }}</td><td class="r">{{ it.pisValor | currency:'BRL' }}</td>
                <td class="r">{{ it.cofinsValor | currency:'BRL' }}</td>
              </tr>
            }
          </tbody>
        </table>

        <div class="nf__tot">
          <span>Produtos: <b>{{ n.totalProduto | currency:'BRL' }}</b></span>
          <span>ICMS: <b>{{ n.icmsValor | currency:'BRL' }}</b></span>
          <span>ICMS-ST: <b>{{ n.icmsValorSt | currency:'BRL' }}</b></span>
          <span>IPI: <b>{{ n.ipiValor | currency:'BRL' }}</b></span>
          <span>PIS: <b>{{ n.pis | currency:'BRL' }}</b></span>
          <span>COFINS: <b>{{ n.cofins | currency:'BRL' }}</b></span>
          <span class="nf__total">Total: <b>{{ n.totalNota | currency:'BRL' }}</b></span>
        </div>

        <div class="nf__acoes">
          <button mat-stroked-button routerLink="/notas"><mat-icon>arrow_back</mat-icon> Voltar</button>
          @if (!n.cancelada && !n.autorizada && auth.podeIncluir(22)) {
            <button mat-flat-button color="primary" [disabled]="ocupado()" (click)="transmitir(n.id)">
              <mat-icon>cloud_upload</mat-icon> Transmitir NF-e
            </button>
          }
          @if (!n.cancelada) {
            <button mat-stroked-button (click)="baixarXml(n.id)"><mat-icon>download</mat-icon> Baixar XML</button>
          }
          <button mat-stroked-button (click)="abrirDanfe(n.id)"><mat-icon>picture_as_pdf</mat-icon> DANFE</button>
          @if (!n.cancelada && auth.podeIncluir(22)) {
            <button mat-stroked-button (click)="referenciar(n)"><mat-icon>note_add</mat-icon> Nota referenciada</button>
          }
          @if (n.autorizada && auth.podeExcluir(22)) {
            <button mat-stroked-button color="warn" [disabled]="ocupado()" (click)="cancelarNfe(n.id)">
              <mat-icon>block</mat-icon> Cancelar NF-e
            </button>
          }
          @if (!n.cancelada && !n.autorizada && auth.podeExcluir(22)) {
            <button mat-stroked-button color="warn" (click)="cancelar(n.id)"><mat-icon>block</mat-icon> Cancelar nota</button>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .nf { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .nf__cab { display: flex; gap: 1.5rem; flex-wrap: wrap; align-items: center; padding: .75rem 1rem; background: var(--sge-brand-soft); border-radius: 8px; }
    .nf__status { margin-left: auto; font-weight: 600; color: var(--sge-brand); }
    .nf__cancel { color: #b71c1c; }
    .nf__ok { color: #1b5e20; }
    .nf__nfe { display: flex; gap: 2rem; flex-wrap: wrap; padding: .6rem 1rem; background: #e8f5e9; border-radius: 8px; }
    .nf__nfe > div { display: flex; flex-direction: column; }
    .nf__lbl { font-size: .72rem; color: var(--sge-text-muted); text-transform: uppercase; }
    .nf__chave { font-family: monospace; letter-spacing: .5px; }
    .nf__tab { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .nf__tab th, .nf__tab td { padding: .2rem .5rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .nf__tab th { color: var(--sge-text-secondary); font-size: .76rem; font-weight: 600; background: var(--sge-table-head); }
    .nf__tab tbody tr:nth-child(even) { background: var(--sge-zebra); }
    .nf__tab .r { text-align: right; }
    .nf__tot { display: flex; gap: 1.2rem; flex-wrap: wrap; padding: .75rem 1rem; background: #f5f6fb; border-radius: 8px; }
    .nf__total { margin-left: auto; font-size: 1.05rem; color: var(--sge-brand); }
    .nf__acoes { display: flex; gap: .5rem; }
  `],
})
export class NotaFichaComponent {
  private readonly notas = inject(NotasService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  private readonly dialog = inject(MatDialog);
  protected readonly auth = inject(AuthService);

  readonly nota = signal<Nota | null>(null);
  readonly carregando = signal(false);
  readonly ocupado = signal(false);

  constructor() {
    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      const id = Number(pm.get('id'));
      if (id) this.carregar(id);
    });
  }

  formatarData(seg: number): string {
    return seg > 0 ? new Date(seg * 1000).toLocaleDateString('pt-BR') : '—';
  }

  /** Agrupa a chave de 44 díg em blocos de 4 para leitura. */
  formatarChave(chave: string): string {
    return (chave || '').replace(/(.{4})/g, '$1 ').trim();
  }

  transmitir(id: number): void {
    this.ocupado.set(true);
    this.notas.transmitir(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (r) => {
        this.ocupado.set(false);
        this.snack.open(
          r.autorizada ? `NF-e ${r.numero} autorizada. Chave ${r.chaveAcesso}` : `Rejeitada: ${r.motivo}`,
          'OK', { duration: 6000 });
        this.carregar(id);
      },
      error: (e) => { this.ocupado.set(false); this.erro(e, 'Falha ao transmitir a NF-e.'); },
    });
  }

  referenciar(n: Nota): void {
    this.dialog.open(NotaReferenciadaDialogComponent, { data: { numeroOriginal: n.numero } })
      .afterClosed().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((dados) => {
        if (!dados) return;
        this.ocupado.set(true);
        this.notas.referenciar(n.id, dados).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
          next: (r) => {
            this.ocupado.set(false);
            this.snack.open('Nota referenciada emitida.', 'OK', { duration: 3000 });
            this.router.navigate(['/notas', r.id]);
          },
          error: (e) => { this.ocupado.set(false); this.erro(e, 'Falha ao emitir a nota referenciada.'); },
        });
      });
  }

  baixarXml(id: number): void {
    this.notas.baixarXml(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url; a.download = `nfe-${id}.xml`; a.click();
        URL.revokeObjectURL(url);
      },
      error: (e) => this.erro(e, 'Falha ao baixar o XML.'),
    });
  }

  abrirDanfe(id: number): void {
    this.notas.baixarDanfe(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        window.open(url, '_blank');
        setTimeout(() => URL.revokeObjectURL(url), 60_000);
      },
      error: (e) => this.erro(e, 'Falha ao gerar o DANFE.'),
    });
  }

  cancelarNfe(id: number): void {
    const justificativa = prompt('Justificativa do cancelamento (mínimo 15 caracteres):') ?? '';
    if (justificativa.trim().length < 15) {
      this.snack.open('Justificativa precisa de ao menos 15 caracteres.', 'OK', { duration: 4000 });
      return;
    }
    this.ocupado.set(true);
    this.notas.cancelarNfe(id, justificativa.trim()).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.ocupado.set(false);
        this.snack.open('NF-e cancelada (financeiro e estoque estornados).', 'OK', { duration: 4000 });
        this.carregar(id);
      },
      error: (e) => { this.ocupado.set(false); this.erro(e, 'Falha ao cancelar a NF-e.'); },
    });
  }

  private erro(e: unknown, padrao: string): void {
    const msg = (e as { error?: { erros?: string[] } })?.error?.erros?.[0] ?? padrao;
    this.snack.open(msg, 'OK', { duration: 5000 });
  }

  cancelar(id: number): void {
    if (!confirm('Cancelar a nota? Isso estorna o financeiro e o estoque do pedido.')) return;
    this.notas.cancelar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Nota cancelada (financeiro e estoque estornados).', 'OK', { duration: 4000 }); this.carregar(id); },
      error: () => this.snack.open('Falha ao cancelar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.carregando.set(true);
    this.notas.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (n) => { this.nota.set(n); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Nota não encontrada.', 'OK', { duration: 4000 }); },
    });
  }
}

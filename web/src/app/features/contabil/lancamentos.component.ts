import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CurrencyPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ContabilService, LanctoContabil } from '../../core/contabil.service';
import { LookupsService } from '../../core/lookups.service';
import { ItemLookup } from '../../core/models/item-lookup';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';
import { SgeDecimalInputDirective } from '../../shared/sge-decimal-input.directive';

/** Lançamentos contábeis manuais (arq_lancto): partida dobrada simples (1 débito × 1 crédito). */
@Component({
  selector: 'app-lancamentos',
  imports: [
    FormsModule, CurrencyPipe, DatePipe, SgePageHeaderComponent,
    MatButtonModule, MatIconModule, MatFormFieldModule, MatInputModule, MatSelectModule, SgeDecimalInputDirective,
  ],
  template: `
    <sge-page-header titulo="Lançamentos Contábeis" icone="post_add" />

    <div class="lc">
      <section class="novo">
        <mat-form-field appearance="outline" class="g2"><mat-label>Conta débito</mat-label>
          <mat-select [(ngModel)]="deb"><mat-option [value]="0">—</mat-option>
            @for (c of contas(); track c.id) { <mat-option [value]="c.id">{{ c.descricao }}</mat-option> }</mat-select></mat-form-field>
        <mat-form-field appearance="outline" class="g2"><mat-label>Conta crédito</mat-label>
          <mat-select [(ngModel)]="cred"><mat-option [value]="0">—</mat-option>
            @for (c of contas(); track c.id) { <mat-option [value]="c.id">{{ c.descricao }}</mat-option> }</mat-select></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Valor</mat-label>
          <input matInput type="text" inputmode="decimal" sgeDecimalInput [(ngModel)]="valor" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Data</mat-label>
          <input matInput type="date" [(ngModel)]="data_" /></mat-form-field>
        <mat-form-field appearance="outline" class="g2"><mat-label>Histórico</mat-label>
          <input matInput [(ngModel)]="historico" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Documento</mat-label>
          <input matInput [(ngModel)]="documento" /></mat-form-field>
        <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="lancar()">
          <mat-icon>add</mat-icon> Lançar
        </button>
      </section>

      <section class="filtro">
        <mat-form-field appearance="outline"><mat-label>De</mat-label>
          <input matInput type="date" [(ngModel)]="ini" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Até</mat-label>
          <input matInput type="date" [(ngModel)]="fim" /></mat-form-field>
        <button mat-stroked-button (click)="buscar()"><mat-icon>search</mat-icon> Listar</button>
      </section>

      <table class="grade">
        <thead><tr><th>Data</th><th>Débito</th><th>Crédito</th><th>Histórico</th><th>Doc.</th><th class="n">Valor</th><th></th></tr></thead>
        <tbody>
          @for (l of lancamentos(); track l.id) {
            <tr>
              <td>{{ l.data * 1000 | date:'dd/MM/yyyy' }}</td>
              <td>{{ l.contaDeb }}</td><td>{{ l.contaCred }}</td>
              <td>{{ l.historico }}</td><td>{{ l.documento }}</td>
              <td class="n">{{ l.valor | currency:'BRL':'symbol':'1.2-2' }}</td>
              <td><button mat-icon-button color="warn" (click)="excluir(l)"><mat-icon>delete</mat-icon></button></td>
            </tr>
          } @empty { <tr><td colspan="7" class="vazio">Sem lançamentos no período. Use o filtro acima.</td></tr> }
        </tbody>
      </table>
    </div>
  `,
  styles: [`
    .lc { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .novo { display: flex; gap: .6rem; flex-wrap: wrap; align-items: center; padding: .6rem; border: 1px solid #edeef3; border-radius: 6px; }
    .novo > mat-form-field { flex: 1; min-width: 130px; } .novo .g2 { flex: 2; min-width: 200px; }
    .filtro { display: flex; gap: .6rem; align-items: center; }
    .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .grade th, .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid #edeef3; }
    .grade th { font-size: .8rem; color: rgba(0,0,0,.72); font-weight: 600; background: #eef0f8; }
    .grade th.n, .grade td.n { text-align: right; }
    .grade tbody tr:nth-child(even) { background: #f6f7fb; }
    .vazio { color: rgba(0,0,0,.55); font-style: italic; }
  `],
})
export class LancamentosComponent {
  private readonly contabil = inject(ContabilService);
  private readonly lookups = inject(LookupsService);
  private readonly snack = inject(MatSnackBar);
  private readonly destroyRef = inject(DestroyRef);

  readonly contas = signal<ItemLookup[]>([]);
  readonly deb = signal(0); readonly cred = signal(0); readonly valor = signal<number | null>(null);
  readonly data_ = signal(this.hoje()); readonly historico = signal(''); readonly documento = signal('');
  readonly salvando = signal(false);
  readonly ini = signal(this.primeiroDiaMes()); readonly fim = signal(this.hoje());
  readonly lancamentos = signal<LanctoContabil[]>([]);

  constructor() {
    this.lookups.contasContabeis().pipe(takeUntilDestroyed(this.destroyRef)).subscribe((c) => this.contas.set(c));
    this.buscar();
  }

  buscar(): void {
    if (!this.ini() || !this.fim()) return;
    this.contabil.listarLancamentos(this.epoch(this.ini()), this.epoch(this.fim(), true))
      .pipe(takeUntilDestroyed(this.destroyRef)).subscribe((l) => this.lancamentos.set(l));
  }

  lancar(): void {
    this.salvando.set(true);
    this.contabil.criarLancamento({
      idContaDeb: this.deb(), idContaCred: this.cred(), valor: Number(this.valor()) || 0,
      dataLancto: this.epoch(this.data_()), historico: this.historico(), documento: this.documento(), idTransContabil: 0,
    }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.salvando.set(false);
        this.snack.open('Lançamento registrado.', 'OK', { duration: 2500 });
        this.deb.set(0); this.cred.set(0); this.valor.set(null); this.historico.set(''); this.documento.set('');
        this.buscar();
      },
      error: (e) => {
        this.salvando.set(false);
        const erros = e?.error?.erros as string[] | undefined;
        this.snack.open(erros?.length ? erros.join(' ') : 'Falha ao lançar.', 'OK', { duration: 5000 });
      },
    });
  }

  excluir(l: LanctoContabil): void {
    if (!confirm('Excluir (estornar) este lançamento?')) return;
    this.contabil.excluirLancamento(l.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => { this.snack.open('Lançamento excluído.', 'OK', { duration: 2500 }); this.buscar(); },
      error: () => this.snack.open('Não foi possível excluir.', 'OK', { duration: 4000 }),
    });
  }

  private epoch(d: string, fimDia = false): number {
    return d ? Math.floor(new Date(d + (fimDia ? 'T23:59:59' : 'T00:00:00')).getTime() / 1000) : 0;
  }
  private hoje(): string { return this.iso(new Date()); }
  private primeiroDiaMes(): string { const d = new Date(); d.setDate(1); return this.iso(d); }
  private iso(d: Date): string { return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`; }
}

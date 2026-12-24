import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { EmpresasService } from '../../core/empresas.service';
import { IntegracoesService } from '../../core/integracoes.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

const ROTINA = 117;
const CRT_OPCOES: ItemLookup[] = [
  { id: 1, descricao: '1 - Simples Nacional' },
  { id: 2, descricao: '2 - Simples Nacional (excesso de sublimite)' },
  { id: 3, descricao: '3 - Regime Normal' },
];

/** Ficha de Empresa/Emitente — identidade + fiscal (CRT/CSOSN/alíquotas) + e-mail (SMTP). Reusa o &lt;sge-ficha&gt;. */
@Component({
  selector: 'app-empresas-ficha',
  imports: [
    RouterLink, SgeFichaComponent, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Nova empresa' : 'Empresa / Emitente'" icone="business">
      <a mat-icon-button routerLink="/empresas" aria-label="Voltar à lista" matTooltip="Voltar"><mat-icon>arrow_back</mat-icon></a>
    </sge-page-header>

    <div class="ficha-page">
      @if (carregando() || buscandoCnpj()) { <mat-progress-bar mode="indeterminate" /> }
      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha [config]="cfg" [modelo]="m" [erros]="erros()" [salvando]="salvando()"
                     [podeSalvar]="podeSalvar()" (salvar)="onSalvar($event)" (acaoCampo)="onBuscarCnpj($event)">
            <button acoes mat-stroked-button routerLink="/empresas"><mat-icon>arrow_back</mat-icon> Voltar à lista</button>
            @if (auth.podeIncluir(rotina)) { <button acoes mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button> }
          </sge-ficha>
        }
      }
    </div>
  `,
  styles: [`.ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }`],
})
export class EmpresasFichaComponent {
  private readonly empresas = inject(EmpresasService);
  private readonly integracoes = inject(IntegracoesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);
  protected readonly rotina = ROTINA;

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly empresaId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly buscandoCnpj = signal(false);
  readonly erros = signal<string[]>([]);

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  constructor() {
    this.lookups.naturezasJuridicas().pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((nat) => this.config.set(this.montarConfig(nat)));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.empresaId.set(null);
        this.modelo.set({ crt: 1, csosn: '101', portaSmtp: '587' });
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  onSalvar(valores: Record<string, unknown>): void {
    this.erros.set([]);
    this.salvando.set(true);
    const req = this.modo() === 'novo'
      ? this.empresas.criar(valores)
      : this.empresas.atualizar(this.empresaId()!, valores);
    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (e) => {
        this.salvando.set(false);
        this.snack.open('Empresa salva.', 'OK', { duration: 3000 });
        const id = Number(e['id']);
        if (this.modo() === 'novo') void this.router.navigate(['/empresas', id]);
        else this.carregar(id);
      },
      error: (err: HttpErrorResponse) => { this.salvando.set(false); this.erros.set(this.extrairErros(err)); },
    });
  }

  /** Lupa no campo CNPJ: consulta a Receita Federal e preenche os campos que a empresa comporta. */
  onBuscarCnpj(ev: { campo: string; valor: unknown; valores: Record<string, unknown> }): void {
    if (ev.campo !== 'cnpjCpf') return;
    const cnpj = String(ev.valor ?? '').replace(/\D/g, '');
    if (cnpj.length !== 14) {
      this.snack.open('Digite um CNPJ com 14 dígitos antes de buscar.', 'OK', { duration: 4000 });
      return;
    }
    this.erros.set([]);
    this.buscandoCnpj.set(true);
    this.integracoes.consultarCnpj(cnpj).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (d) => {
        this.buscandoCnpj.set(false);
        const local = [d.municipio, d.uf].filter((p) => !!p).join('/');
        // Mescla sobre os valores atuais do form (preserva o que o usuário já digitou).
        this.modelo.set({
          ...ev.valores,
          cnpjCpf: d.cnpj,
          razaoSocial: d.razaoSocial,
          nomeFantasia: d.nomeFantasia,
          local: local || ev.valores['local'],
        });
        const ativa = d.situacaoCadastral?.toUpperCase().includes('ATIVA');
        this.snack.open(
          ativa ? 'Dados do CNPJ preenchidos.' : `Dados preenchidos — situação: ${d.situacaoCadastral || 'desconhecida'}.`,
          'OK', { duration: 4000 });
      },
      error: (err: HttpErrorResponse) => {
        this.buscandoCnpj.set(false);
        const msgs = this.extrairErros(err);
        this.erros.set(msgs);
        this.snack.open(msgs[0] ?? 'Não foi possível consultar o CNPJ.', 'OK', { duration: 5000 });
      },
    });
  }

  novo(): void { void this.router.navigate(['/empresas', 'novo']); }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.empresaId.set(id);
    this.carregando.set(true);
    this.modelo.set(null);
    this.empresas.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (e) => { this.modelo.set(e); this.carregando.set(false); },
      error: () => { this.carregando.set(false); this.snack.open('Empresa não encontrada.', 'OK', { duration: 4000 }); },
    });
  }

  private montarConfig(naturezas: ItemLookup[]): FichaConfig {
    return {
      titulo: 'Empresa / Emitente',
      campos: [
        { campo: 'codigo', rotulo: 'Código' },
        { campo: 'crt', rotulo: 'Regime (CRT)', tipo: 'select', opcoes: CRT_OPCOES, largura: 2 },
        { campo: 'razaoSocial', rotulo: 'Razão social', largura: 4 },
        { campo: 'nomeFantasia', rotulo: 'Nome fantasia', largura: 3 },
        { campo: 'cnpjCpf', rotulo: 'CNPJ / CPF', acao: { icone: 'search', tooltip: 'Buscar dados na Receita Federal pelo CNPJ' } },
        { campo: 'ieRg', rotulo: 'IE / RG', largura: 2, atalho: { rotulo: 'Isento', valor: 'ISENTO' } },
        { campo: 'im', rotulo: 'Inscrição municipal', largura: 2, atalho: { rotulo: 'Isento', valor: 'ISENTO' } },
        { campo: 'idNatJuridica', rotulo: 'Natureza jurídica', tipo: 'select', opcoes: naturezas, largura: 2 },
        { campo: 'local', rotulo: 'Local' },
        { campo: 'csosn', rotulo: 'CSOSN padrão' },
        { campo: 'aliqPermSn', rotulo: 'Alíq. permitida SN %', tipo: 'numero' },
        { campo: 'creditoIcms', rotulo: 'Crédito ICMS %', tipo: 'numero' },
        { campo: 'aliqMatPrima', rotulo: 'Alíq. matéria-prima %', tipo: 'numero' },
        { campo: 'aliqPisEnt', rotulo: 'PIS entrada %', tipo: 'numero' },
        { campo: 'aliqPisSai', rotulo: 'PIS saída %', tipo: 'numero' },
        { campo: 'aliqCofinsEnt', rotulo: 'COFINS entrada %', tipo: 'numero' },
        { campo: 'aliqCofinsSai', rotulo: 'COFINS saída %', tipo: 'numero' },
        { campo: 'transContabil', rotulo: 'Transmite contábil', tipo: 'booleano' },
        { campo: 'emailSmtp', rotulo: 'E-mail (SMTP)', largura: 2 },
        { campo: 'servidorSmtp', rotulo: 'Servidor SMTP', largura: 2 },
        { campo: 'portaSmtp', rotulo: 'Porta' },
        { campo: 'sslSmtp', rotulo: 'SSL', tipo: 'booleano' },
        { campo: 'senhaSmtp', rotulo: 'Senha SMTP', tipo: 'senha', largura: 2 },
        { campo: 'observacoes', rotulo: 'Observações', tipo: 'textarea', largura: 4 },
      ],
    };
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') return Object.values(corpo.errors as Record<string, string[]>).flat();
    return ['Não foi possível salvar a empresa.'];
  }
}

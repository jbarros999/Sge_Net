import { Component, DestroyRef, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTooltipModule } from '@angular/material/tooltip';
import { FormsModule } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { forkJoin, Subject, debounceTime, switchMap } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { LookupsService } from '../../core/lookups.service';
import { CorrentistasService } from '../../core/correntistas.service';
import { IntegracoesService, DadosCnpj } from '../../core/integracoes.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig, CampoFicha } from '../../shared/sge-ficha/sge-ficha.types';
import { SgeGradeFilhoComponent } from '../../shared/sge-grade-filho/sge-grade-filho.component';
import { ColunaLista } from '../../shared/sge-lista/sge-lista.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

const STATUS_ATIVO = 121;
type Linha = Record<string, unknown>;

/**
 * Ficha unificada de Correntista (abas Identificação / Endereços / Contatos). Identificação reusa
 * o &lt;sge-ficha&gt; embutido (sem barra própria); Endereços/Contatos são grades-filho 1:N. Salva
 * mestre + filhos juntos (paridade com o funSave do legado). Nas próximas fases, os papéis
 * (cliente/fornecedor/…) entram como novas abas aqui.
 */
@Component({
  selector: 'app-correntistas-ficha',
  imports: [
    RouterLink, FormsModule, SgeFichaComponent, SgeGradeFilhoComponent, SgePageHeaderComponent,
    MatTabsModule, MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule, MatSlideToggleModule,
    MatAutocompleteModule, MatFormFieldModule, MatInputModule,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Novo correntista' : 'Correntista'" icone="contacts">
      <a mat-icon-button routerLink="/correntistas" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page">
      @if (carregando() || buscandoCnpj()) { <mat-progress-bar mode="indeterminate" /> }

      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <mat-tab-group>
            <mat-tab label="Identificação">
              <sge-ficha #fichaMestre [config]="cfg" [modelo]="m" [erros]="erros()" [mostrarAcoes]="false"
                         (acaoCampo)="onBuscarCnpj($event)" />
            </mat-tab>
            <mat-tab label="Endereços">
              <sge-grade-filho titulo="Endereços" [colunas]="colsEndereco" [campos]="camposEndereco"
                               [(linhas)]="enderecos" />
            </mat-tab>
            <mat-tab label="Contatos">
              <sge-grade-filho titulo="Contatos" [colunas]="colsContato" [campos]="camposContato"
                               [(linhas)]="contatos" />
            </mat-tab>
            <mat-tab label="CNAEs">
              <div class="cnaes">
                <mat-form-field appearance="outline" class="busca">
                  <mat-label>Adicionar CNAE (código ou descrição)</mat-label>
                  <input matInput [matAutocomplete]="acn" [(ngModel)]="cnaeTexto" (ngModelChange)="buscarCnae($event)" />
                  <mat-autocomplete #acn="matAutocomplete" (optionSelected)="addCnae($event.option.value)">
                    @for (o of cnaeOpcoes(); track o.id) { <mat-option [value]="o">{{ o.descricao }}</mat-option> }
                  </mat-autocomplete>
                </mat-form-field>
                <table class="grade">
                  <thead><tr><th>CNAE</th><th></th></tr></thead>
                  <tbody>
                    @for (c of cnaes(); track c.id) {
                      <tr><td>{{ c.descricao }}</td>
                        <td><button mat-icon-button color="warn" (click)="removeCnae(c.id)"><mat-icon>delete</mat-icon></button></td></tr>
                    } @empty { <tr><td colspan="2" class="vazio">Nenhum CNAE vinculado.</td></tr> }
                  </tbody>
                </table>
              </div>
            </mat-tab>
            <mat-tab label="Cliente">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehCliente" color="primary">É cliente</mat-slide-toggle>
                @if (ehCliente()) {
                  @if (configCliente(); as cc) {
                    <sge-ficha #fichaCliente [config]="cc" [modelo]="modeloCliente()" [mostrarAcoes]="false" />
                  }
                } @else {
                  <p class="papel__off">Ao salvar com isto desligado, o correntista deixa de ser cliente (remove a ficha comercial).</p>
                }
              </div>
            </mat-tab>
            <mat-tab label="Fornecedor">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehFornecedor" color="primary">É fornecedor</mat-slide-toggle>
                @if (ehFornecedor()) {
                  @if (configFornecedor(); as cf) {
                    <sge-ficha #fichaFornecedor [config]="cf" [modelo]="modeloFornecedor()" [mostrarAcoes]="false" />
                  }
                } @else {
                  <p class="papel__off">Ao salvar com isto desligado, o correntista deixa de ser fornecedor (remove a ficha comercial).</p>
                }
              </div>
            </mat-tab>
            <mat-tab label="Vendedor">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehVendedor" color="primary">É vendedor</mat-slide-toggle>
                @if (ehVendedor()) {
                  @if (configVendedor(); as cv) {
                    <sge-ficha #fichaVendedor [config]="cv" [modelo]="modeloVendedor()" [mostrarAcoes]="false" />
                  }
                } @else { <p class="papel__off">Desligado: ao salvar, deixa de ser vendedor.</p> }
              </div>
            </mat-tab>
            <mat-tab label="Comprador">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehComprador" color="primary">É comprador</mat-slide-toggle>
                @if (ehComprador()) {
                  @if (configComprador(); as cc) {
                    <sge-ficha #fichaComprador [config]="cc" [modelo]="modeloComprador()" [mostrarAcoes]="false" />
                  }
                } @else { <p class="papel__off">Desligado: ao salvar, deixa de ser comprador.</p> }
              </div>
            </mat-tab>
            <mat-tab label="Transportador">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehTransportador" color="primary">É transportador</mat-slide-toggle>
                @if (ehTransportador()) {
                  @if (configTransportador(); as ct) {
                    <sge-ficha #fichaTransportador [config]="ct" [modelo]="modeloTransportador()" [mostrarAcoes]="false" />
                  }
                } @else { <p class="papel__off">Desligado: ao salvar, deixa de ser transportador.</p> }
              </div>
            </mat-tab>
            <mat-tab label="Funcionário">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehFuncionario" color="primary">É funcionário</mat-slide-toggle>
                @if (ehFuncionario()) {
                  @if (configFuncionario(); as cfu) {
                    <sge-ficha #fichaFuncionario [config]="cfu" [modelo]="modeloFuncionario()" [mostrarAcoes]="false" />
                  }
                } @else { <p class="papel__off">Desligado: ao salvar, deixa de ser funcionário.</p> }
              </div>
            </mat-tab>
            <mat-tab label="Meeiro">
              <div class="papel">
                <mat-slide-toggle [(ngModel)]="ehMeeiro" color="primary">É meeiro (fornecedor de MP)</mat-slide-toggle>
                @if (ehMeeiro()) {
                  @if (configMeeiro(); as cme) {
                    <sge-ficha #fichaMeeiro [config]="cme" [modelo]="modeloMeeiro()" [mostrarAcoes]="false" />
                  }
                } @else { <p class="papel__off">Desligado: ao salvar, deixa de ser meeiro.</p> }
              </div>
            </mat-tab>
          </mat-tab-group>

          <div class="ficha-page__acoes">
            @if (podeSalvar()) {
              <button mat-flat-button class="sge-btn-brand" [disabled]="salvando()" (click)="salvar()">
                <mat-icon>save</mat-icon> Salvar
              </button>
            }
            <button mat-stroked-button routerLink="/correntistas">
              <mat-icon>arrow_back</mat-icon> Voltar à lista
            </button>
            @if (auth.podeIncluir(rotina)) {
              <button mat-stroked-button (click)="novo()"><mat-icon>add</mat-icon> Novo</button>
            }
            @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
              <button mat-stroked-button color="warn" (click)="inativar()"><mat-icon>block</mat-icon> Inativar</button>
            }
          </div>
        }
      }
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__acoes { display: flex; gap: .5rem; flex-wrap: wrap; }
    mat-tab-group { padding-top: .5rem; }
    .papel { display: flex; flex-direction: column; gap: 1rem; padding-top: .75rem; }
    .papel__off { color: var(--sge-text-muted); font-style: italic; margin: 0; }
    .cnaes { display: flex; flex-direction: column; gap: .6rem; padding-top: .75rem; }
    .cnaes .busca { max-width: 560px; }
    .cnaes .grade { width: 100%; border-collapse: collapse; font-size: .85rem; }
    .cnaes .grade th, .cnaes .grade td { text-align: left; padding: .25rem .6rem; border-bottom: 1px solid var(--sge-border-subtle); }
    .cnaes .grade th { background: var(--sge-table-head); font-weight: 600; }
    .cnaes .vazio { color: var(--sge-text-muted); font-style: italic; }
  `],
})
export class CorrentistasFichaComponent {
  private readonly correntistas = inject(CorrentistasService);
  private readonly integracoes = inject(IntegracoesService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  private readonly fichaMestre = viewChild<SgeFichaComponent>('fichaMestre');
  private readonly fichaCliente = viewChild<SgeFichaComponent>('fichaCliente');
  private readonly fichaFornecedor = viewChild<SgeFichaComponent>('fichaFornecedor');
  private readonly fichaVendedor = viewChild<SgeFichaComponent>('fichaVendedor');
  private readonly fichaComprador = viewChild<SgeFichaComponent>('fichaComprador');
  private readonly fichaTransportador = viewChild<SgeFichaComponent>('fichaTransportador');
  private readonly fichaFuncionario = viewChild<SgeFichaComponent>('fichaFuncionario');
  private readonly fichaMeeiro = viewChild<SgeFichaComponent>('fichaMeeiro');

  /** idRotina de Correntista — base do gating dos botões. */
  protected readonly rotina = 98;

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly enderecos = signal<Linha[]>([]);
  readonly contatos = signal<Linha[]>([]);
  readonly cnaes = signal<ItemLookup[]>([]);
  readonly cnaeTexto = signal('');
  readonly cnaeOpcoes = signal<ItemLookup[]>([]);
  private readonly cnaeBusca$ = new Subject<string>();
  // Papéis (abas Cliente/Fornecedor).
  readonly configCliente = signal<FichaConfig | null>(null);
  readonly configFornecedor = signal<FichaConfig | null>(null);
  readonly modeloCliente = signal<Record<string, unknown>>({});
  readonly modeloFornecedor = signal<Record<string, unknown>>({});
  readonly ehCliente = signal(false);
  readonly ehFornecedor = signal(false);
  // Papéis Fase 3
  readonly configVendedor = signal<FichaConfig | null>(null);
  readonly configComprador = signal<FichaConfig | null>(null);
  readonly configTransportador = signal<FichaConfig | null>(null);
  readonly configFuncionario = signal<FichaConfig | null>(null);
  readonly configMeeiro = signal<FichaConfig | null>(null);
  readonly modeloVendedor = signal<Record<string, unknown>>({});
  readonly modeloComprador = signal<Record<string, unknown>>({});
  readonly modeloTransportador = signal<Record<string, unknown>>({});
  readonly modeloFuncionario = signal<Record<string, unknown>>({});
  readonly modeloMeeiro = signal<Record<string, unknown>>({});
  readonly ehVendedor = signal(false);
  readonly ehComprador = signal(false);
  readonly ehTransportador = signal(false);
  readonly ehFuncionario = signal(false);
  readonly ehMeeiro = signal(false);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly correntistaId = signal<number | null>(null);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly buscandoCnpj = signal(false);
  readonly erros = signal<string[]>([]);
  /** UFs do lookup (id + "SP - São Paulo") — usadas p/ mapear a sigla da Receita ao idUf do endereço. */
  private ufsLookup: ItemLookup[] = [];

  // Colunas exibidas nas grades (campos texto principais).
  readonly colsEndereco: ColunaLista<Linha>[] = [
    { campo: 'logradouro', titulo: 'Logradouro' },
    { campo: 'numero', titulo: 'Número' },
    { campo: 'bairro', titulo: 'Bairro' },
    { campo: 'cep', titulo: 'CEP' },
  ];
  readonly colsContato: ColunaLista<Linha>[] = [
    { campo: 'nome', titulo: 'Nome' },
    { campo: 'cargo', titulo: 'Cargo' },
    { campo: 'meioContato', titulo: 'Contato' },
  ];

  // Campos do editor de endereço (UF→Município em cascata).
  camposEndereco: CampoFicha[] = [];
  camposContato: CampoFicha[] = [];

  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  buscarCnae(v: string | ItemLookup): void {
    if (typeof v === 'string' && v.trim().length >= 2) this.cnaeBusca$.next(v.trim());
  }
  addCnae(o: ItemLookup): void {
    if (!this.cnaes().some((c) => c.id === o.id)) this.cnaes.update((cs) => [...cs, o]);
    this.cnaeTexto.set(''); this.cnaeOpcoes.set([]);
  }
  removeCnae(id: number): void {
    this.cnaes.update((cs) => cs.filter((c) => c.id !== id));
  }

  constructor() {
    forkJoin({
      naturezas: this.lookups.naturezasJuridicas(),
      categorias: this.lookups.categoriasCorrentista(),
      status: this.lookups.statusCorrentista(),
      ufs: this.lookups.ufs(),
      paises: this.lookups.paises(),
      meios: this.lookups.meiosContato(),
      formas: this.lookups.formasPagamento(),
      formulas: this.lookups.formulasPagamento(),
      tabprecos: this.lookups.tabelasPreco(),
      vendedores: this.lookups.vendedores(),
      compradores: this.lookups.compradores(),
      transportadores: this.lookups.transportadores(),
      comissoes: this.lookups.comissoes(),
      funcionarios: this.lookups.funcionarios(),
      catVendedor: this.lookups.categoriasRotina(34),
      catComprador: this.lookups.categoriasRotina(54),
      catTransportador: this.lookups.categoriasRotina(114),
      catFuncionario: this.lookups.categoriasRotina(5),
      catMeeiro: this.lookups.categoriasRotina(120),
      catEndereco: this.lookups.categoriasEndereco(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lk) => {
        this.ufsLookup = lk.ufs;
        this.config.set(this.montarConfigMestre(lk));
        this.camposEndereco = this.montarCamposEndereco(lk.ufs, lk.paises, lk.catEndereco);
        this.camposContato = this.montarCamposContato(lk.meios);
        this.configCliente.set(this.montarConfigCliente(lk));
        this.configFornecedor.set(this.montarConfigFornecedor(lk));
        this.configVendedor.set(this.montarConfigVendedor(lk));
        this.configComprador.set(this.montarConfigComprador(lk));
        this.configTransportador.set(this.montarConfigTransportador(lk));
        this.configFuncionario.set(this.montarConfigFuncionario(lk));
        this.configMeeiro.set(this.montarConfigMeeiro(lk));
      });

    this.cnaeBusca$.pipe(
      debounceTime(250),
      switchMap((termo) => this.lookups.cnae(termo)),
      takeUntilDestroyed(this.destroyRef),
    ).subscribe((opts) => this.cnaeOpcoes.set(opts));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.correntistaId.set(null);
        this.modelo.set({ idStatus: STATUS_ATIVO });
        this.enderecos.set([]);
        this.contatos.set([]);
        this.cnaes.set([]);
        this.ehCliente.set(false);
        this.ehFornecedor.set(false);
        this.modeloCliente.set({});
        this.modeloFornecedor.set({});
        this.ehVendedor.set(false);
        this.ehComprador.set(false);
        this.ehTransportador.set(false);
        this.ehFuncionario.set(false);
        this.ehMeeiro.set(false);
        this.modeloVendedor.set({});
        this.modeloComprador.set({});
        this.modeloTransportador.set({});
        this.modeloFuncionario.set({});
        this.modeloMeeiro.set({});
        return;
      }
      this.carregar(Number(idStr));
    });
  }

  salvar(): void {
    const ficha = this.fichaMestre();
    if (!ficha) return;
    this.erros.set([]);
    this.salvando.set(true);
    const dados = {
      ...ficha.form().getRawValue(),
      enderecos: this.enderecos(),
      contatos: this.contatos(),
      cnaes: this.cnaes().map((c) => c.id),
      cliente: this.ehCliente() ? (this.fichaCliente()?.form().getRawValue() ?? null) : null,
      fornecedor: this.ehFornecedor() ? (this.fichaFornecedor()?.form().getRawValue() ?? null) : null,
      vendedor: this.ehVendedor() ? (this.fichaVendedor()?.form().getRawValue() ?? null) : null,
      comprador: this.ehComprador() ? (this.fichaComprador()?.form().getRawValue() ?? null) : null,
      transportador: this.ehTransportador() ? (this.fichaTransportador()?.form().getRawValue() ?? null) : null,
      funcionario: this.ehFuncionario() ? (this.fichaFuncionario()?.form().getRawValue() ?? null) : null,
      meeiro: this.ehMeeiro() ? (this.fichaMeeiro()?.form().getRawValue() ?? null) : null,
    };
    const req = this.modo() === 'novo'
      ? this.correntistas.criar(dados)
      : this.correntistas.atualizar(this.correntistaId()!, dados);

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => {
        this.salvando.set(false);
        this.snack.open('Correntista salvo com sucesso.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') void this.router.navigate(['/correntistas', c.id]);
        else this.carregar(c.id);
      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  /** Lupa do CNPJ no cabeçalho: consulta a Receita, preenche a identificação e o 1º endereço. */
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
        // Mescla sobre os valores atuais do cabeçalho (preserva o que o usuário já digitou).
        this.modelo.set({
          ...ev.valores,
          cnpjCpf: d.cnpj,
          razaoSocial: d.razaoSocial,
          nomeFantasia: d.nomeFantasia,
          local: local || ev.valores['local'],
        });
        this.aplicarEnderecoCnpj(d);
        const ativa = d.situacaoCadastral?.toUpperCase().includes('ATIVA');
        this.snack.open(
          ativa ? 'Dados do CNPJ preenchidos. Confira o endereço na aba Endereços (escolha o município).'
                : `Dados preenchidos — situação: ${d.situacaoCadastral || 'desconhecida'}.`,
          'OK', { duration: 6000 });
      },
      error: (err: HttpErrorResponse) => {
        this.buscandoCnpj.set(false);
        const msgs = this.extrairErros(err);
        this.erros.set(msgs);
        this.snack.open(msgs[0] ?? 'Não foi possível consultar o CNPJ.', 'OK', { duration: 5000 });
      },
    });
  }

  /** Monta/atualiza o 1º endereço com os dados da Receita (texto + UF; o município fica pro usuário, via cascata). */
  private aplicarEnderecoCnpj(d: DadosCnpj): void {
    const dadosReceita: Linha = {
      cep: d.cep, logradouro: d.logradouro, numero: d.numero,
      complemento: d.complemento, bairro: d.bairro, idUf: this.resolverIdUf(d.uf),
    };
    const atuais = this.enderecos();
    this.enderecos.set(atuais.length === 0
      ? [dadosReceita]
      : [{ ...atuais[0], ...dadosReceita }, ...atuais.slice(1)]);
  }

  /** Mapeia a sigla da UF da Receita (ex.: "SP") ao idUf do lookup ("SP - São Paulo"). 0 se não achar. */
  private resolverIdUf(uf: string): number {
    const sigla = (uf ?? '').trim().toUpperCase();
    if (!sigla) return 0;
    const achado = this.ufsLookup.find((u) => u.descricao.trim().toUpperCase().startsWith(sigla + ' '));
    return achado ? Number(achado.id) : 0;
  }

  novo(): void {
    void this.router.navigate(['/correntistas', 'novo']);
  }

  inativar(): void {
    const id = this.correntistaId();
    if (id === null || !confirm('Confirma a inativação deste correntista?')) return;
    this.correntistas.inativar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.snack.open('Correntista inativado.', 'OK', { duration: 3000 });
        void this.router.navigate(['/correntistas']);
      },
      error: () => this.snack.open('Falha ao inativar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.correntistaId.set(id);
    this.carregando.set(true);
    this.modelo.set(null);
    this.correntistas.obter(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (c) => {
        const { enderecos, contatos, cnaes, cliente, fornecedor, vendedor, comprador, transportador, funcionario, meeiro, ...mestre } = c;
        this.modelo.set(mestre as unknown as Record<string, unknown>);
        this.enderecos.set((enderecos ?? []) as unknown as Linha[]);
        this.contatos.set((contatos ?? []) as unknown as Linha[]);
        this.cnaes.set((cnaes ?? []).map((cn) => ({ id: cn.id, descricao: `${cn.codigo} - ${cn.descricao}` })));
        this.ehCliente.set(cliente != null);
        this.ehFornecedor.set(fornecedor != null);
        this.modeloCliente.set((cliente ?? {}) as unknown as Record<string, unknown>);
        this.modeloFornecedor.set((fornecedor ?? {}) as unknown as Record<string, unknown>);
        this.ehVendedor.set(vendedor != null);
        this.ehComprador.set(comprador != null);
        this.ehTransportador.set(transportador != null);
        this.ehFuncionario.set(funcionario != null);
        this.ehMeeiro.set(meeiro != null);
        this.modeloVendedor.set((vendedor ?? {}) as unknown as Record<string, unknown>);
        this.modeloComprador.set((comprador ?? {}) as unknown as Record<string, unknown>);
        this.modeloTransportador.set((transportador ?? {}) as unknown as Record<string, unknown>);
        this.modeloFuncionario.set((funcionario ?? {}) as unknown as Record<string, unknown>);
        this.modeloMeeiro.set((meeiro ?? {}) as unknown as Record<string, unknown>);
        this.carregando.set(false);
      },
      error: () => {
        this.carregando.set(false);
        this.snack.open('Correntista não encontrado.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar o correntista.'];
  }

  private montarConfigMestre(lk: {
    naturezas: ItemLookup[]; categorias: ItemLookup[]; status: ItemLookup[];
  }): FichaConfig {
    return {
      titulo: 'Correntista',
      campos: [
        { campo: 'codigo', rotulo: 'Código (auto se vazio)' },
        { campo: 'idStatus', rotulo: 'Status', tipo: 'select', opcoes: lk.status },
        { campo: 'idCategoria', rotulo: 'Tipo (PF/PJ)', tipo: 'select', opcoes: lk.categorias, largura: 2 },
        { campo: 'razaoSocial', rotulo: 'Razão social / Nome', largura: 3 },
        { campo: 'nomeFantasia', rotulo: 'Nome fantasia', largura: 2 },
        { campo: 'local', rotulo: 'Filial / Local', largura: 2 },
        { campo: 'cnpjCpf', rotulo: 'CNPJ / CPF', acao: { icone: 'search', tooltip: 'Buscar dados na Receita Federal pelo CNPJ' } },
        { campo: 'ieRg', rotulo: 'IE / RG', largura: 2, atalho: { rotulo: 'Isento', valor: 'ISENTO' } },
        { campo: 'idNatJuridica', rotulo: 'Natureza jurídica', tipo: 'select', opcoes: lk.naturezas, largura: 2 },
        { campo: 'codigoBarra', rotulo: 'Cód. barras' },
        { campo: 'eanEntrega', rotulo: 'EAN entrega' },
        { campo: 'eanCobranca', rotulo: 'EAN cobrança' },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }

  private montarCamposEndereco(ufs: ItemLookup[], paises: ItemLookup[], catEndereco: ItemLookup[]): CampoFicha[] {
    return [
      { campo: 'idCategoria', rotulo: 'Tipo (Faturamento/Entrega/Cobrança)', tipo: 'select', largura: 2, opcoes: catEndereco },
      { campo: 'cep', rotulo: 'CEP' },
      { campo: 'logradouro', rotulo: 'Logradouro', largura: 3 },
      { campo: 'numero', rotulo: 'Número' },
      { campo: 'complemento', rotulo: 'Complemento', largura: 2 },
      { campo: 'bairro', rotulo: 'Bairro', largura: 2 },
      { campo: 'idUf', rotulo: 'UF', tipo: 'select', opcoes: ufs },
      // Município depende da UF (cascata): recarrega ao mudar a UF.
      { campo: 'idMunicipio', rotulo: 'Município', tipo: 'select', largura: 2,
        dependeDe: 'idUf', carregarOpcoes: (uf) => this.lookups.municipios(Number(uf)) },
      { campo: 'idPais', rotulo: 'País', tipo: 'select', opcoes: paises },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ];
  }

  private montarCamposContato(meios: ItemLookup[]): CampoFicha[] {
    return [
      { campo: 'nome', rotulo: 'Nome', largura: 2 },
      { campo: 'cargo', rotulo: 'Cargo', largura: 2 },
      { campo: 'idMeiosContato', rotulo: 'Meio', tipo: 'select', opcoes: meios },
      { campo: 'meioContato', rotulo: 'Contato (nº / e-mail)', largura: 2 },
      { campo: 'cnpjCpf', rotulo: 'CNPJ/CPF' },
      { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
    ];
  }

  private montarConfigCliente(lk: {
    vendedores: ItemLookup[]; transportadores: ItemLookup[]; formas: ItemLookup[];
    formulas: ItemLookup[]; tabprecos: ItemLookup[];
  }): FichaConfig {
    return {
      titulo: 'Cliente',
      campos: [
        { campo: 'idVendedor', rotulo: 'Vendedor', tipo: 'select', opcoes: lk.vendedores, largura: 2 },
        { campo: 'idTransportador', rotulo: 'Transportador', tipo: 'select', opcoes: lk.transportadores, largura: 2 },
        { campo: 'idFormaPagto', rotulo: 'Forma de pagamento', tipo: 'select', opcoes: lk.formas, largura: 2 },
        { campo: 'idFormulaPagto', rotulo: 'Fórmula de pagamento', tipo: 'select', opcoes: lk.formulas, largura: 2 },
        { campo: 'idTabPreco', rotulo: 'Tabela de preço', tipo: 'select', opcoes: lk.tabprecos, largura: 2 },
        { campo: 'prazoPagto', rotulo: 'Prazo de pagamento', largura: 2 },
        { campo: 'limiteCredito', rotulo: 'Limite de crédito', tipo: 'moeda' },
        { campo: 'desconto', rotulo: 'Desconto %', tipo: 'numero' },
        { campo: 'codSuframa', rotulo: 'Cód. SUFRAMA' },
        { campo: 'referencias', rotulo: 'Referências', tipo: 'textarea', largura: 2 },
        { campo: 'roteiroEntrega', rotulo: 'Roteiro de entrega', tipo: 'textarea', largura: 2 },
        { campo: 'valorUltVenda', rotulo: 'Últ. venda (R$)', tipo: 'moeda', somenteLeitura: true },
        { campo: 'fatAnual', rotulo: 'Faturamento anual (R$)', tipo: 'moeda', somenteLeitura: true },
      ],
    };
  }

  private montarConfigFornecedor(lk: {
    compradores: ItemLookup[]; transportadores: ItemLookup[]; formas: ItemLookup[];
    formulas: ItemLookup[]; tabprecos: ItemLookup[];
  }): FichaConfig {
    return {
      titulo: 'Fornecedor',
      campos: [
        { campo: 'idComprador', rotulo: 'Comprador', tipo: 'select', opcoes: lk.compradores, largura: 2 },
        { campo: 'idTransportador', rotulo: 'Transportador', tipo: 'select', opcoes: lk.transportadores, largura: 2 },
        { campo: 'idFormaPagto', rotulo: 'Forma de pagamento', tipo: 'select', opcoes: lk.formas, largura: 2 },
        { campo: 'idFormulaPagto', rotulo: 'Fórmula de pagamento', tipo: 'select', opcoes: lk.formulas, largura: 2 },
        { campo: 'idTabPreco', rotulo: 'Tabela de preço', tipo: 'select', opcoes: lk.tabprecos, largura: 2 },
        { campo: 'prazoPagto', rotulo: 'Prazo de pagamento', largura: 2 },
        { campo: 'limiteCredito', rotulo: 'Limite de crédito', tipo: 'moeda' },
        { campo: 'desconto', rotulo: 'Desconto %', tipo: 'numero' },
        { campo: 'referencias', rotulo: 'Referências', tipo: 'textarea', largura: 4 },
        { campo: 'valorUltCompra', rotulo: 'Últ. compra (R$)', tipo: 'moeda', somenteLeitura: true },
        { campo: 'fatAnual', rotulo: 'Faturamento anual (R$)', tipo: 'moeda', somenteLeitura: true },
      ],
    };
  }

  private montarConfigVendedor(lk: { catVendedor: ItemLookup[]; comissoes: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Vendedor',
      campos: [
        { campo: 'codigo', rotulo: 'Código' },
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.catVendedor, largura: 2 },
        { campo: 'idComissao', rotulo: 'Tabela de comissão', tipo: 'select', opcoes: lk.comissoes, largura: 2 },
        { campo: 'comissao', rotulo: 'Comissão %', tipo: 'numero' },
        { campo: 'limiteCredito', rotulo: 'Limite de crédito', tipo: 'moeda' },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
        { campo: 'valorUltVenda', rotulo: 'Últ. venda (R$)', tipo: 'moeda', somenteLeitura: true },
      ],
    };
  }

  private montarConfigComprador(lk: { catComprador: ItemLookup[]; comissoes: ItemLookup[]; funcionarios: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Comprador',
      campos: [
        { campo: 'codigo', rotulo: 'Código' },
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.catComprador, largura: 2 },
        { campo: 'idFuncionario', rotulo: 'Funcionário', tipo: 'select', opcoes: lk.funcionarios, largura: 2 },
        { campo: 'regiao', rotulo: 'Região' },
        { campo: 'idComissao', rotulo: 'Tabela de comissão', tipo: 'select', opcoes: lk.comissoes, largura: 2 },
        { campo: 'comissao', rotulo: 'Comissão %', tipo: 'numero' },
        { campo: 'limiteCredito', rotulo: 'Limite de crédito', tipo: 'moeda' },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
        { campo: 'valorUltVenda', rotulo: 'Últ. compra (R$)', tipo: 'moeda', somenteLeitura: true },
      ],
    };
  }

  private montarConfigTransportador(lk: { catTransportador: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Transportador',
      campos: [
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.catTransportador, largura: 2 },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }

  private montarConfigMeeiro(lk: { catMeeiro: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Meeiro',
      campos: [
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.catMeeiro, largura: 2 },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }

  private montarConfigFuncionario(lk: { catFuncionario: ItemLookup[]; ufs: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Funcionário',
      campos: [
        { campo: 'codigo', rotulo: 'Código' },
        { campo: 'idCategoria', rotulo: 'Cargo/Categoria', tipo: 'select', opcoes: lk.catFuncionario, largura: 2 },
        { campo: 'razaoSocial', rotulo: 'Nome', largura: 3 },
        { campo: 'nomeFantasia', rotulo: 'Apelido' },
        { campo: 'cpf', rotulo: 'CPF' },
        { campo: 'rg', rotulo: 'RG' },
        { campo: 'cep', rotulo: 'CEP' },
        { campo: 'logradouro', rotulo: 'Logradouro', largura: 3 },
        { campo: 'numero', rotulo: 'Número' },
        { campo: 'complemento', rotulo: 'Complemento', largura: 2 },
        { campo: 'bairro', rotulo: 'Bairro', largura: 2 },
        { campo: 'idUf', rotulo: 'UF', tipo: 'select', opcoes: lk.ufs },
        { campo: 'municipio', rotulo: 'Município', largura: 2 },
        { campo: 'referencias', rotulo: 'Referências', tipo: 'textarea', largura: 2 },
        { campo: 'observacao', rotulo: 'Observação', tipo: 'textarea', largura: 4 },
      ],
    };
  }
}

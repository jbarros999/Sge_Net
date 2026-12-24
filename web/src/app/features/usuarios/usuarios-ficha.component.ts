import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { SgeSelectBuscaComponent } from '../../shared/sge-select-busca/sge-select-busca.component';
import { forkJoin } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';
import { AuthService } from '../../core/auth.service';
import { EmpresaLoginOpcao } from '../../core/auth.service';
import { EmpresasService } from '../../core/empresas.service';
import { LookupsService } from '../../core/lookups.service';
import { UsuariosService } from '../../core/usuarios.service';
import { SgeFichaComponent } from '../../shared/sge-ficha/sge-ficha.component';
import { FichaConfig } from '../../shared/sge-ficha/sge-ficha.types';
import { SgePageHeaderComponent } from '../../shared/sge-page-header/sge-page-header.component';

/** Status Ativo da rotina Usuário (default no cadastro novo). */
const STATUS_ATIVO = 81;

/**
 * Ficha de Usuário (criar/editar/inativar). Senha trafega só na escrita (campo password);
 * em branco na edição = mantém a senha atual. Status/Categoria são lookups da rotina 48.
 */
@Component({
  selector: 'app-usuarios-ficha',
  imports: [
    RouterLink, FormsModule, SgeFichaComponent, SgePageHeaderComponent,
    MatIconModule, MatButtonModule, MatProgressBarModule, MatTooltipModule,
    MatFormFieldModule, SgeSelectBuscaComponent,
  ],
  template: `
    <sge-page-header [titulo]="modo() === 'novo' ? 'Novo usuário' : 'Usuário'" icone="manage_accounts">
      <a mat-icon-button routerLink="/usuarios" aria-label="Voltar à lista" matTooltip="Voltar">
        <mat-icon>arrow_back</mat-icon>
      </a>
    </sge-page-header>

    <div class="ficha-page">
      @if (carregando()) { <mat-progress-bar mode="indeterminate" /> }

      @if (config(); as cfg) {
        @if (modelo(); as m) {
          <sge-ficha [config]="cfg" [modelo]="m" [erros]="erros()" [salvando]="salvando()"
                     [podeSalvar]="podeSalvar()" (salvar)="onSalvar($event)">
            <button acoes mat-stroked-button routerLink="/usuarios">
              <mat-icon>arrow_back</mat-icon> Voltar à lista
            </button>
            @if (auth.podeIncluir(rotina)) {
              <button acoes mat-stroked-button (click)="novo()">
                <mat-icon>add</mat-icon> Novo
              </button>
            }
            @if (modo() === 'edicao' && auth.podeExcluir(rotina)) {
              <button acoes mat-stroked-button color="warn" (click)="inativar()">
                <mat-icon>block</mat-icon> Inativar
              </button>
            }
          </sge-ficha>
          @if (modo() === 'edicao' && auth.acessoTotal()) {
            <sge-select-busca rotulo="Empresa"
                              placeholder="Selecione uma empresa"
                              [permitirLimpar]="false"
                              [opcoes]="empresasOpcoes()"
                              [disabled]="salvandoEmpresa()"
                              [ngModel]="empresaAtual()"
                              (ngModelChange)="definirEmpresa($event)" />
          }
          @if (modo() === 'edicao' && !auth.acessoTotal()) {
            <p class="ficha-page__dica">Empresa: {{ empresaNome() }}</p>
          }
          @if (modo() === 'edicao') {
            <p class="ficha-page__dica">Informe uma nova senha para substituí-la; deixe em branco para manter a atual.</p>
          }
        }
      }
    </div>
  `,
  styles: [`
    .ficha-page { display: flex; flex-direction: column; gap: 1rem; margin-top: 1rem; }
    .ficha-page__dica { color: var(--sge-text-secondary); font-size: .85rem; margin: 0; }
  `],
})
export class UsuariosFichaComponent {
  private readonly usuarios = inject(UsuariosService);
  private readonly empresasService = inject(EmpresasService);
  private readonly lookups = inject(LookupsService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snack = inject(MatSnackBar);
  protected readonly auth = inject(AuthService);

  /** idRotina de Usuário (_cad_rotinas) — base do gating dos botões. */
  protected readonly rotina = 48;

  /** Salvar = Incluir (novo) / Alterar (edição). */
  podeSalvar(): boolean {
    return this.modo() === 'novo' ? this.auth.podeIncluir(this.rotina) : this.auth.podeAlterar(this.rotina);
  }

  readonly config = signal<FichaConfig | null>(null);
  readonly modelo = signal<Record<string, unknown> | null>(null);
  readonly modo = signal<'novo' | 'edicao'>('novo');
  readonly usuarioId = signal<number | null>(null);
  readonly empresaAtual = signal<number>(0);
  readonly empresaNome = signal('');
  readonly empresas = signal<EmpresaLoginOpcao[]>([]);
  readonly empresasOpcoes = computed(() =>
    this.empresas().map((e) => ({ id: e.id, descricao: e.razaoSocial })));
  readonly salvandoEmpresa = signal(false);
  readonly carregando = signal(false);
  readonly salvando = signal(false);
  readonly erros = signal<string[]>([]);

  constructor() {
    if (this.auth.acessoTotal()) {
      this.empresasService.opcoesAdministracao()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (empresas) => this.empresas.set(empresas),
          error: () => this.snack.open('Falha ao carregar empresas.', 'OK', { duration: 4000 }),
        });
    }

    forkJoin({
      status: this.lookups.statusUsuario(),
      categorias: this.lookups.categoriasUsuario(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((lk) => this.config.set(this.montarConfig(lk)));

    this.rota.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((pm) => {
      this.erros.set([]);
      const idStr = pm.get('id');
      if (!idStr) {
        this.modo.set('novo');
        this.rotularSenha('Senha');
        this.usuarioId.set(null);
        this.empresaAtual.set(0);
        this.empresaNome.set('');
        this.modelo.set({ idStatus: STATUS_ATIVO, acessoTotal: false });
        return;
      }
      this.rotularSenha('Nova senha');
      this.carregar(Number(idStr));
    });
  }

  onSalvar(valores: Record<string, unknown>): void {
    this.erros.set([]);
    this.salvando.set(true);
    const req = this.modo() === 'novo'
      ? this.usuarios.criar(valores)
      : this.usuarios.atualizar(this.usuarioId()!, valores);

    req.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (u) => {
        this.salvando.set(false);
        this.snack.open('Usuário salvo com sucesso.', 'OK', { duration: 3000 });
        if (this.modo() === 'novo') {
          void this.router.navigate(['/usuarios', u.id]);
        } else {
          this.carregar(u.id);
        }

      },
      error: (err: HttpErrorResponse) => {
        this.salvando.set(false);
        this.erros.set(this.extrairErros(err));
      },
    });
  }

  definirEmpresa(idEmpresa: number): void {
    const id = this.usuarioId();
    if (id === null || idEmpresa <= 0 || idEmpresa === this.empresaAtual()) return;
    const veioDeSemEmpresa = this.rota.snapshot.queryParamMap.get('semEmpresa') === 'true';
    this.salvandoEmpresa.set(true);
    this.usuarios.definirEmpresa(id, idEmpresa).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.empresaAtual.set(idEmpresa);
        this.salvandoEmpresa.set(false);
        this.snack.open('Empresa do usuário atualizada.', 'OK', { duration: 3000 });
        if (veioDeSemEmpresa) {
          void this.router.navigate(['/usuarios/sem-empresa']);
        } else if (idEmpresa !== this.auth.usuario()?.idEmpresa) {
          void this.router.navigate(['/usuarios']);
        }
      },
      error: () => {
        this.salvandoEmpresa.set(false);
        this.snack.open('Falha ao atualizar a empresa do usuário.', 'OK', { duration: 4000 });
      },
    });
  }

  novo(): void {
    void this.router.navigate(['/usuarios', 'novo']);
  }

  inativar(): void {
    const id = this.usuarioId();
    if (id === null || !confirm('Confirma a inativação deste usuário?')) return;
    this.usuarios.inativar(id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.snack.open('Usuário inativado.', 'OK', { duration: 3000 });
        void this.router.navigate(['/usuarios']);
      },
      error: () => this.snack.open('Falha ao inativar.', 'OK', { duration: 4000 }),
    });
  }

  private carregar(id: number): void {
    this.modo.set('edicao');
    this.usuarioId.set(id);
    this.carregando.set(true);
    this.modelo.set(null);
    const requisicao = this.rota.snapshot.queryParamMap.get('semEmpresa') === 'true'
      ? this.usuarios.obterSemEmpresa(id)
      : this.usuarios.obter(id);
    requisicao.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (u) => {
        // Senha sempre vazia ao abrir (em branco = mantém).
        this.modelo.set({ ...(u as unknown as Record<string, unknown>), senha: '' });
        this.empresaAtual.set(u.idEmpresa);
        this.empresaNome.set(u.empresaNome);
        this.carregando.set(false);
      },
      error: () => {
        this.carregando.set(false);
        this.snack.open('Usuário não encontrado.', 'OK', { duration: 4000 });
      },
    });
  }

  private extrairErros(err: HttpErrorResponse): string[] {
    const corpo = err.error;
    if (corpo?.erros && Array.isArray(corpo.erros)) return corpo.erros;
    if (corpo?.errors && typeof corpo.errors === 'object') {
      return Object.values(corpo.errors as Record<string, string[]>).flat();
    }
    return ['Não foi possível salvar o usuário.'];
  }

  private montarConfig(lk: { status: ItemLookup[]; categorias: ItemLookup[] }): FichaConfig {
    return {
      titulo: 'Usuário',
      campos: [
        { campo: 'login', rotulo: 'Login', largura: 2 },
        { campo: 'senha', rotulo: this.modo() === 'edicao' ? 'Nova senha' : 'Senha', tipo: 'senha', largura: 2 },
        { campo: 'idStatus', rotulo: 'Status', tipo: 'select', opcoes: lk.status },
        { campo: 'idCategoria', rotulo: 'Categoria', tipo: 'select', opcoes: lk.categorias },
      ],
    };
  }

  private rotularSenha(rotulo: string): void {
    this.config.update((config) => config
      ? {
          ...config,
          campos: config.campos.map((campo) =>
            campo.campo === 'senha' ? { ...campo, rotulo } : campo,
          ),
        }
      : null);
  }
}

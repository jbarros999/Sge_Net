import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/auth.service';
import { UsuarioListItem } from '../../core/models/usuario';
import { UsuariosService } from '../../core/usuarios.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Usuário (_cad_rotinas) — base do controle de acesso. */
const ROTINA_USUARIO = 48;

/** Tela de consulta de Usuários: fornece a config ao &lt;sge-lista&gt; genérico. */
@Component({
  selector: 'app-usuarios-lista',
  imports: [SgeListaComponent, RouterLink, MatButtonModule, MatIconModule],
  template: `
    @if (auth.acessoTotal()) {
      <a mat-stroked-button routerLink="/usuarios/sem-empresa" class="usuarios-lista__sem-empresa">
        <mat-icon>person_search</mat-icon> Usuários sem empresa
      </a>
    }
    <sge-lista [config]="config" />
  `,
  styles: [`.usuarios-lista__sem-empresa { margin-top: 1rem; }`],
})
export class UsuariosListaComponent {
  private readonly usuarios = inject(UsuariosService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<UsuarioListItem> = {
    titulo: 'Usuários',
    icone: 'manage_accounts',
    placeholderBusca: 'Login',
    ordenarPorPadrao: 'login',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'login', titulo: 'Login' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
      { campo: 'categoriaDescricao', titulo: 'Categoria', ordenavel: false },
    ],
    buscar: (filtro) => this.usuarios.listar(filtro),
    aoSelecionar: (u) => void this.router.navigate(['/usuarios', u.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_USUARIO)
      ? () => void this.router.navigate(['/usuarios', 'novo'])
      : undefined,
    aoInativar: this.auth.podeExcluir(ROTINA_USUARIO)
      ? (u) => this.usuarios.inativar(u.id)
      : undefined,
  };
}

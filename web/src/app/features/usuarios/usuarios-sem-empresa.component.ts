import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { AuthService } from '../../core/auth.service';
import { UsuarioListItem } from '../../core/models/usuario';
import { UsuariosService } from '../../core/usuarios.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

@Component({
  selector: 'app-usuarios-sem-empresa',
  imports: [RouterLink, MatButtonModule, MatIconModule, SgeListaComponent],
  template: `
    <a mat-stroked-button routerLink="/usuarios" class="usuarios-sem-empresa__voltar">
      <mat-icon>arrow_back</mat-icon> Voltar aos usuários
    </a>
    <p>Selecione um usuário para atribuir uma empresa.</p>
    <sge-lista [config]="config" />
  `,
  styles: [`.usuarios-sem-empresa__voltar { margin-top: 1rem; }`],
})
export class UsuariosSemEmpresaComponent {
  private readonly usuarios = inject(UsuariosService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<UsuarioListItem> = {
    titulo: 'Usuários sem empresa',
    icone: 'person_search',
    placeholderBusca: 'Login',
    ordenarPorPadrao: 'login',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'login', titulo: 'Login' },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
      { campo: 'categoriaDescricao', titulo: 'Categoria', ordenavel: false },
    ],
    buscar: (filtro) => this.usuarios.listarSemEmpresa(filtro),
    aoSelecionar: (u) => void this.router.navigate(['/usuarios', u.id], { queryParams: { semEmpresa: true } }),
  };

  constructor() {
    if (!this.auth.acessoTotal()) void this.router.navigate(['/usuarios']);
  }
}

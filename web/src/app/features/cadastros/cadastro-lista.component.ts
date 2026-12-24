import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { CadastroService } from '../../core/cadastro.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';
import { CadastroDef, obterCadastro } from './cadastro-registry';

/** Lista genérica de cadastro auxiliar — resolve a config pela rota (data.tipo) e alimenta o <sge-lista>. */
@Component({
  selector: 'app-cadastro-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class CadastroListaComponent {
  private readonly cadastros = inject(CadastroService);
  private readonly router = inject(Router);
  private readonly rota = inject(ActivatedRoute);
  private readonly auth = inject(AuthService);

  private readonly def: CadastroDef = obterCadastro(this.rota.snapshot.data['tipo'])!;

  readonly config: ListaConfig<Record<string, unknown>> = {
    titulo: this.def.titulo,
    icone: this.def.icone,
    ordenarPorPadrao: this.def.ordenarPorPadrao,
    placeholderBusca: this.def.placeholderBusca,
    tamanhoPagina: 25,
    colunas: this.def.colunas,
    buscar: (filtro) => this.cadastros.listar(this.def.endpoint, filtro),
    aoSelecionar: (item) => void this.router.navigate(['/tabelas', this.def.slug, item['id']]),
    aoNovo: this.auth.podeIncluir(this.def.idRotina)
      ? () => void this.router.navigate(['/tabelas', this.def.slug, 'novo'])
      : undefined,
    aoInativar: this.def.permiteInativar && this.auth.podeExcluir(this.def.idRotina)
      ? (item) => this.cadastros.inativar(this.def.endpoint, Number(item['id']))
      : undefined,
  };
}

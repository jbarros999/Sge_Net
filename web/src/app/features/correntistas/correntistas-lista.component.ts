import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { CorrentistaListItem } from '../../core/models/correntista';
import { CorrentistasService } from '../../core/correntistas.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

/** idRotina de Correntista (_cad_rotinas) — base do controle de acesso. */
const ROTINA_CORRENTISTA = 98;

/** Tela de consulta de Correntistas: fornece a config ao &lt;sge-lista&gt; genérico. */
@Component({
  selector: 'app-correntistas-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class CorrentistasListaComponent {
  private readonly correntistas = inject(CorrentistasService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<CorrentistaListItem> = {
    titulo: 'Correntistas',
    icone: 'contacts',
    placeholderBusca: 'Razão social, fantasia, CNPJ/CPF ou código',
    ordenarPorPadrao: 'razaoSocial',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'razaoSocial', titulo: 'Razão Social' },
      { campo: 'nomeFantasia', titulo: 'Nome Fantasia' },
      { campo: 'local', titulo: 'Filial / Local', chaveOrdenacao: 'local' },
      { campo: 'cnpjCpf', titulo: 'CNPJ/CPF', ordenavel: false },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.correntistas.listar(filtro),
    aoSelecionar: (c) => void this.router.navigate(['/correntistas', c.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_CORRENTISTA)
      ? () => void this.router.navigate(['/correntistas', 'novo'])
      : undefined,
    aoInativar: this.auth.podeExcluir(ROTINA_CORRENTISTA)
      ? (c) => this.correntistas.inativar(c.id)
      : undefined,
  };
}

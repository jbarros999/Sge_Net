import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/auth.service';
import { EmpresaListItem, EmpresasService } from '../../core/empresas.service';
import { SgeListaComponent } from '../../shared/sge-lista/sge-lista.component';
import { ListaConfig } from '../../shared/sge-lista/sge-lista.types';

const ROTINA_EMPRESA = 117;

@Component({
  selector: 'app-empresas-lista',
  imports: [SgeListaComponent],
  template: `<sge-lista [config]="config" />`,
})
export class EmpresasListaComponent {
  private readonly empresas = inject(EmpresasService);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  readonly config: ListaConfig<EmpresaListItem> = {
    titulo: 'Empresas / Emitentes',
    icone: 'business',
    placeholderBusca: 'Razão social, fantasia, CNPJ ou código',
    ordenarPorPadrao: 'razaoSocial',
    tamanhoPagina: 25,
    colunas: [
      { campo: 'codigo', titulo: 'Código' },
      { campo: 'razaoSocial', titulo: 'Razão Social' },
      { campo: 'nomeFantasia', titulo: 'Fantasia' },
      { campo: 'cnpjCpf', titulo: 'CNPJ/CPF', ordenavel: false },
      { campo: 'crt', titulo: 'CRT', tipo: 'inteiro', ordenavel: false },
      { campo: 'statusDescricao', titulo: 'Status', chaveOrdenacao: 'status' },
    ],
    buscar: (filtro) => this.empresas.listar(filtro),
    aoSelecionar: (e) => void this.router.navigate(['/empresas', e.id]),
    aoNovo: this.auth.podeIncluir(ROTINA_EMPRESA)
      ? () => void this.router.navigate(['/empresas', 'novo'])
      : undefined,
  };
}

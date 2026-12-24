import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

/** Dados públicos de CNPJ (Receita Federal via BrasilAPI/ReceitaWS) para prefill de cadastros. */
export interface DadosCnpj {
  cnpj: string; razaoSocial: string; nomeFantasia: string; situacaoCadastral: string;
  logradouro: string; numero: string; complemento: string; bairro: string;
  municipio: string; uf: string; cep: string; telefone: string; email: string;
  cnaeCodigo: string; cnaeDescricao: string; naturezaJuridicaCodigo: string; naturezaJuridica: string; porte: string;
}

/** Integrações externas (consulta de CNPJ etc.). Reusável por Empresa, Correntista e futuros cadastros. */
@Injectable({ providedIn: 'root' })
export class IntegracoesService {
  private readonly http = inject(HttpClient);

  /** Consulta dados públicos do CNPJ na Receita Federal para preencher um cadastro. */
  consultarCnpj(cnpj: string): Observable<DadosCnpj> {
    const digitos = (cnpj ?? '').replace(/\D/g, '');
    return this.http.get<DadosCnpj>(`${environment.apiBaseUrl}/integracoes/cnpj/${digitos}`);
  }
}

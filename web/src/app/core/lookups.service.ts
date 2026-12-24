import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { ItemLookup } from './models/item-lookup';

/** Lookups da ficha de Produto (status, categorias, unidades, situações tributárias, fornecedores). */
@Injectable({ providedIn: 'root' })
export class LookupsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiBaseUrl}/lookups`;

  status(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/status`);
  }

  categorias(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/categorias`);
  }

  unidades(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/unidades`);
  }

  situacoesTributarias(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/situacoes-tributarias`);
  }

  rotinas(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/rotinas`);
  }

  /** Fornecedores (join cad_fornecedores ⋈ cad_correntistas). Sem termo = lista completa. */
  fornecedores(termo?: string): Observable<ItemLookup[]> {
    let params = new HttpParams();
    if (termo?.trim()) params = params.set('termo', termo.trim());
    return this.http.get<ItemLookup[]>(`${this.base}/fornecedores`, { params });
  }

  /** Status da rotina Usuário (Ativo/Inativo/Férias/…). */
  statusUsuario(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/status-usuario`);
  }

  /** Categorias da rotina Usuário (Padrão/Avançado/…). */
  categoriasUsuario(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/categorias-usuario`);
  }

  /** Correntistas (razão social/nome fantasia e local/filial). Sem termo = lista completa. */
  correntistas(termo?: string): Observable<ItemLookup[]> {
    let params = new HttpParams();
    if (termo?.trim()) params = params.set('termo', termo.trim());
    return this.http.get<ItemLookup[]>(`${this.base}/correntistas`, { params });
  }

  // --- Lookups do cadastro de Correntista ---
  naturezasJuridicas(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/naturezas-juridicas`);
  }

  ufs(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/ufs`);
  }

  /** Municípios de uma UF (filtrado — nunca a tabela inteira). */
  municipios(idUf: number): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/municipios`, { params: new HttpParams().set('idUf', idUf) });
  }

  paises(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/paises`);
  }

  meiosContato(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/meios-contato`);
  }

  statusCorrentista(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/status-correntista`);
  }

  categoriasCorrentista(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/categorias-correntista`);
  }

  // --- Lookups dos papéis Cliente/Fornecedor ---
  formasPagamento(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/formas-pagamento`);
  }

  formulasPagamento(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/formulas-pagamento`);
  }

  tabelasPreco(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/tabelas-preco`);
  }

  vendedores(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/vendedores`);
  }

  compradores(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/compradores`);
  }

  transportadores(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/transportadores`);
  }

  comissoes(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/comissoes`);
  }

  funcionarios(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/funcionarios`);
  }

  /** Categorias de qualquer rotina (idRoot) — genérico p/ os papéis. */
  categoriasRotina(idRotina: number): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/categorias-rotina`, { params: new HttpParams().set('idRotina', idRotina) });
  }

  /** Naturezas de operação ativas (CFOP + nome) — pedido/nota. */
  naturezas(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/naturezas`);
  }

  /** Produtos (cad_produtos por CÓDIGO/DESCRIÇÃO) — composição/produção. Sem termo = primeiros N. */
  produtos(termo?: string): Observable<ItemLookup[]> {
    let params = new HttpParams();
    if (termo?.trim()) params = params.set('termo', termo.trim());
    return this.http.get<ItemLookup[]>(`${this.base}/produtos`, { params });
  }

  /** Preço do produto na tabela do correntista (fallback no preço base) — prefill do Pedido. */
  precoProduto(idProduto: number, idCorrentista: number): Observable<{ preco: number }> {
    const params = new HttpParams().set('idProduto', idProduto).set('idCorrentista', idCorrentista);
    return this.http.get<{ preco: number }>(`${this.base}/preco-produto`, { params });
  }

  /** Bancos (tab_bancos) — "Código - Nome". Cheques. */
  bancos(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/bancos`);
  }

  /** Status de uma rotina qualquer (cad_status por idRotina). */
  statusRotina(idRotina: number): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/status-rotina`, { params: new HttpParams().set('idRotina', idRotina) });
  }

  /** Transações contábeis (cad_transcontabil) — combos da baixa de contas. */
  transacoesContabeis(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/transacoes-contabeis`);
  }

  /** Plano de contas (cad_contas) — opcionalmente somente analíticas (idNatureza = 2). */
  contasContabeis(somenteAnaliticas = false): Observable<ItemLookup[]> {
    const params = somenteAnaliticas ? new HttpParams().set('somenteAnaliticas', true) : undefined;
    return this.http.get<ItemLookup[]>(`${this.base}/contas-contabeis`, params ? { params } : undefined);
  }

  /** Grupos referenciais do plano de contas (cad_contasreferencial). */
  contasReferenciais(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/contas-referenciais`);
  }

  /** Categorias de endereço (Faturamento/Entrega/Cobrança). */
  categoriasEndereco(): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/categorias-endereco`);
  }

  /** Busca CNAE (tab_cnae) por código/descrição. */
  cnae(termo: string): Observable<ItemLookup[]> {
    return this.http.get<ItemLookup[]>(`${this.base}/cnae`, { params: new HttpParams().set('termo', termo) });
  }
}

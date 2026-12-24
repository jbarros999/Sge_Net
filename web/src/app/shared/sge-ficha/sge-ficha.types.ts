import { Observable } from 'rxjs';
import { ItemLookup } from '../../core/models/item-lookup';

export type TipoCampo = 'texto' | 'senha' | 'textarea' | 'inteiro' | 'numero' | 'moeda' | 'select' | 'booleano' | 'data';

/** Campo declarativo da ficha (objFicha / clsFicha{Entidade} do SGe). */
export interface CampoFicha {
  /** Propriedade do modelo / chave no form. */
  campo: string;
  /** Rótulo exibido. */
  rotulo: string;
  /** Tipo do controle. Default: 'texto'. */
  tipo?: TipoCampo;
  /** Largura em colunas de uma grade de 4. Default: 1. */
  largura?: 1 | 2 | 3 | 4;
  /** Campo só de leitura (ex.: estoque, que é movimento). Default: false (editável). */
  somenteLeitura?: boolean;
  /** Opções para tipo 'select' (combos de FK: status, categoria, unidade, situação tributária, fornecedor). */
  opcoes?: ItemLookup[];
  /** Chave de lookup carregada dinamicamente para preencher `opcoes` (ex.: 'rotinas'). */
  lookup?: string;
  /** Campo 'select' dependente: nome do campo-pai que dispara o recarregamento das opções (ex.: município depende de UF). */
  dependeDe?: string;
  /** Resolve as opções do select a partir do valor do campo-pai (`dependeDe`). Chamado na carga e a cada mudança do pai. */
  carregarOpcoes?: (valorPai: unknown) => Observable<ItemLookup[]>;
  /** Botão de ação no canto do campo (ex.: lupa p/ buscar CNPJ na Receita). Emite (acaoCampo) com o valor atual. */
  acao?: { icone: string; tooltip?: string };
  /** Checkbox ao lado do campo que fixa um valor e bloqueia a digitação (ex.: IE/RG "Isento"). */
  atalho?: { rotulo: string; valor: string };
}

/** Config que parametriza o &lt;sge-ficha&gt; — equivalente Angular do objFicha. */
export interface FichaConfig {
  titulo: string;
  campos: CampoFicha[];
}

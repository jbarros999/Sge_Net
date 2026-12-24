import { Observable } from 'rxjs';
import { PagedResult } from '../../core/models/paged-result';

export type TipoColuna = 'texto' | 'inteiro' | 'numero' | 'moeda' | 'data';

/** Definição declarativa de uma coluna da grade genérica. */
export interface ColunaLista<T> {
  /** Propriedade do item exibida nesta coluna. */
  campo: Extract<keyof T, string>;
  /** Cabeçalho. */
  titulo: string;
  /** Formatação do valor. Default: 'texto'. 'data' = unix(segundos) → dd/mm/aaaa. */
  tipo?: TipoColuna;
  /** Se false, desabilita a ordenação por esta coluna. Default: true. */
  ordenavel?: boolean;
  /**
   * Chave de ordenação enviada à API quando difere de `campo`
   * (ex.: campo 'quantidadeEstoque' ordena pela chave 'estoque').
   */
  chaveOrdenacao?: string;
  /** Habilita filtro por coluna (FilterBar) nesta coluna, quando a lista tem `comFiltroColuna`. */
  filtravel?: boolean;
  /** Chave de filtro enviada à API. Default: `chaveOrdenacao` ?? `campo`. */
  chaveFiltro?: string;
}

/** Filtro enviado à API (paginação 1-based, igual ao backend). */
export interface FiltroLista {
  termo: string;
  ordenarPor: string;
  descendente: boolean;
  pagina: number;
  tamanho: number;
  /** Filtro por coluna (FilterBar): chaveFiltro → texto. Só presentes os não-vazios. */
  filtros?: Record<string, string>;
}

/**
 * Config que parametriza o &lt;sge-lista&gt; — equivalente Angular do objLista
 * (clsL{Entidade} dirigindo frmFiltroPadrao). Cada entidade fornece a sua.
 */
export interface ListaConfig<T> {
  titulo: string;
  colunas: ColunaLista<T>[];
  ordenarPorPadrao: string;
  /** Direção inicial da ordenação. Default: false (ascendente). Ex.: pedidos = true (mais recente primeiro). */
  descendentePadrao?: boolean;
  tamanhoPagina?: number;
  placeholderBusca?: string;
  /** Mostra a linha de filtro por coluna (FilterBar) sob o cabeçalho. */
  comFiltroColuna?: boolean;
  /** Ícone (Material Icons) exibido no cabeçalho da página. */
  icone?: string;
  /** Fonte de dados (normalmente um método de service que chama a API). */
  buscar: (filtro: FiltroLista) => Observable<PagedResult<T>>;
  /** Ação ao clicar numa linha (tipicamente abrir a ficha). */
  aoSelecionar?: (item: T) => void;
  /** Ação do botão "Novo" no cabeçalho. Ausente = botão oculto. */
  aoNovo?: () => void;
  /**
   * Inativação (soft-delete) de uma linha. Presente = mostra o botão de inativar + modal
   * de confirmação; ausente = sem botão. Deve retornar um Observable que completa no sucesso.
   */
  aoInativar?: (item: T) => Observable<unknown>;

  /**
   * Seleção em lote (checkbox por linha + ação em massa) — ex.: confirmar pedidos marcados.
   * Presente = mostra a coluna de checkboxes + o botão de ação. O `executar` recebe os ids
   * marcados e deve retornar um Observable que completa no sucesso (a lista recarrega).
   */
  selecao?: {
    /** Extrai o id (chave) do item. */
    idDe: (item: T) => number;
    /** Linha selecionável? Default: todas. Ex.: só pedidos em "Aberto". */
    habilitada?: (item: T) => boolean;
    /** Rótulo do botão de ação em massa. */
    acaoRotulo: string;
    /** Ícone (Material) do botão. Default: 'playlist_add_check'. */
    acaoIcone?: string;
    /** Executa a ação sobre os ids marcados. Deve completar no sucesso. */
    executar: (ids: number[]) => Observable<unknown>;
  };
}

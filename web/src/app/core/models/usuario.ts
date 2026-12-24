/** Linha da lista de usuários (GET /api/usuarios). */
export interface UsuarioListItem {
  id: number;
  login: string;
  statusDescricao: string;
  categoriaDescricao: string;
  acessoTotal: boolean;
  ativo: boolean;
}

/** Detalhe de um usuário para edição (GET /api/usuarios/{id}). Nunca traz senha. */
export interface UsuarioDetalhe {
  id: number;
  login: string;
  idStatus: number;
  idCategoria: number;
  idEmpresa: number;
  empresaNome: string;
  acessoTotal: boolean;
}

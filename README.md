# SGe.Net — solution

Reescrita do SGe (VB6) em .NET 10 + Angular. Clean Architecture.
Decisões e levantamento: [`../docs/LEVANTAMENTO-MIGRACAO.md`](../docs/LEVANTAMENTO-MIGRACAO.md).

## Estrutura

```
src/
├── SGe.Net.slnx                       solution (formato .NET 10)
├── src/
│   ├── SGe.Net.Domain/                entidades, value objects, regras (NFe, fiscal)
│   │   ├── Fiscal/                     RegraFiscal (espelho tab_sittrib) + IRegrasFiscaisRepository
│   │   └── NotasFiscais/               NotaFiscal, ItemNotaFiscal, TotaisNotaFiscal (ICMS/IPI/ST)
│   ├── SGe.Net.Application/            use cases / DTOs
│   ├── SGe.Net.Infrastructure/        EF Core + Dapper, MySQL, repositórios
│   └── SGe.Net.Api/                    ASP.NET Core Web API
└── tests/
    └── SGe.Net.Domain.Tests/          xUnit (casos de docs/descoberta/03-calculos-fiscais.md)
```

Regra de dependência: `Api → Application/Infrastructure → Domain`. `Domain` não depende de nada.

## Banco de dados (dev)

MySQL 8 rodando em `127.0.0.1:3307`, banco de validação **`sge_select`** (143 tabelas).
Credenciais **fora do repo** (Regra 4):

```bash
# API — connection string em User Secrets
dotnet user-secrets set "ConnectionStrings:SgeSelect" \
  "Server=127.0.0.1;Port=3307;Database=sge_select;User ID=root;Password=***;AllowPublicKeyRetrieval=True;SslMode=None;CharacterSet=latin1" \
  --project src/SGe.Net.Api

# Testes de integração — via variável de ambiente
export SGE_SELECT_CONN="Server=127.0.0.1;Port=3307;Database=sge_select;User ID=root;Password=***;AllowPublicKeyRetrieval=True;SslMode=None;CharacterSet=latin1"
```

> `CharacterSet=latin1`: o legado grava em CP1252/latin1 (ver `modRST.bas:301`). Manter até a migração de dados transcodificar para utf8mb4.

### Isolamento por empresa

Antes de implantar o login com seleção de empresa, execute `database/migrations/20261223_add_idempresa_to_cad_usuarios.sql` no banco. A coluna começa nula por segurança; atribua cada usuário a um `cad_empresas.idEmpresa` válido antes do primeiro login. O `idCorrentista` legado não deve ser copiado para `idEmpresa`, pois identifica outra tabela. Usuários sem empresa atribuída não conseguem autenticar.

Para fazer a configuração inicial, confira os IDs em `cad_empresas` e atribua manualmente ao menos um usuário administrador, por exemplo: `UPDATE cad_usuarios SET idEmpresa = <idEmpresa> WHERE LOGIN = '<login-admin>';`. Faça a mesma atribuição para os demais usuários. Revise também registros legados com `idEmpresa = 0` em pedidos e contas; eles não serão exibidos enquanto não forem associados à empresa correta.

## Build & test

```bash
dotnet build SGe.Net.slnx
dotnet test  SGe.Net.slnx          # integração se auto-pula sem SGE_SELECT_CONN
```

## Estado atual (2026-06-12)

- ✅ Solution + 6 projetos compilando (.NET 10).
- ✅ **Pilar fiscal** implementado e testado: ICMS/IPI/ICMS-ST por item + totalização (ICMS Isento, ICMS Outros, INSS produtor 2,3%), **dirigido por dados** via `RegraFiscal` (não hardcoda CST). **10 testes de domínio verdes.**
- ✅ **Infrastructure ligada ao MySQL real**: `RegrasFiscaisRepository` lê `tab_sittrib` do `sge_select`; **3 testes de integração verdes** (regra real → cálculo correto). DI na API via User Secrets.
- ⏳ Próximo: entidade **Produtos** ponta a ponta (Infra→Application→Api) + componentes Angular `<sge-lista>`/`<sge-ficha>` (ENTER + autocomplete).

## Convenções

- Dinheiro em `decimal` (o VB6 usava `Single`/float32 — esperar divergência de centavos na migração; documentar, não "consertar" escondido).
- Regras fiscais sempre data-driven (`tab_*`), nunca hardcoded — pilar do desenho original.
- Certificado NFe: **A1 (.pfx)** — fora do repo (`.gitignore`).

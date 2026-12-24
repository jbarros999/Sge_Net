using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Correntistas;

namespace SGe.Net.Application.Correntistas;

/// <summary>Use cases do cadastro de Correntista (identidade + endereços + contatos).</summary>
public sealed class CorrentistaService(ICorrentistaRepository repositorio)
{
    public async Task<PagedResult<CorrentistaListItemDto>> ListarAsync(CorrentistaFiltro filtro, CancellationToken ct = default)
    {
        PagedResult<CorrentistaListItem> page = await repositorio.ListarAsync(filtro, ct);
        var itens = page.Itens
            .Select(c => new CorrentistaListItemDto(c.Id, c.Codigo, c.RazaoSocial, c.NomeFantasia, c.Local, c.CnpjCpf, c.StatusDescricao, c.Ativo))
            .ToList();
        return new PagedResult<CorrentistaListItemDto>(itens, page.Total, page.Pagina, page.Tamanho);
    }

    public async Task<CorrentistaDetalheDto?> ObterAsync(int id, CancellationToken ct = default)
    {
        CorrentistaDetalhe? c = await repositorio.ObterAsync(id, ct);
        return c is null ? null : Mapear(c);
    }

    public async Task<CorrentistaDetalheDto> CriarAsync(CorrentistaInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, null, ct);
        int id = await repositorio.CriarAsync(ParaGravacao(dto), ct);
        return (await ObterAsync(id, ct))!;
    }

    public async Task<CorrentistaDetalheDto?> AtualizarAsync(int id, CorrentistaInputDto dto, CancellationToken ct = default)
    {
        await ValidarAsync(dto, id, ct);
        bool ok = await repositorio.AtualizarAsync(id, ParaGravacao(dto), ct);
        return ok ? await ObterAsync(id, ct) : null;
    }

    public Task<bool> InativarAsync(int id, CancellationToken ct = default) => repositorio.InativarAsync(id, ct);

    private async Task ValidarAsync(CorrentistaInputDto d, int? id, CancellationToken ct)
    {
        var erros = new List<string>();
        if (string.IsNullOrWhiteSpace(d.RazaoSocial))
            erros.Add("A razão social é obrigatória.");
        if (!string.IsNullOrWhiteSpace(d.Codigo) && await repositorio.CodigoExisteAsync(d.Codigo.Trim(), id, ct))
            erros.Add("Já existe um correntista com esse código.");
        string doc = new string((d.CnpjCpf ?? "").Where(char.IsDigit).ToArray());
        if (doc.Length > 0 && !CnpjCpfValido(doc))
            erros.Add("CNPJ/CPF inválido (verifique o número e o dígito verificador).");
        if (erros.Count > 0)
            throw new ValidacaoException(erros);
    }

    /// <summary>Valida o dígito verificador: 11 dígitos = CPF, 14 = CNPJ. Rejeita todos-iguais.</summary>
    private static bool CnpjCpfValido(string d) =>
        d.Length == 11 ? CpfValido(d) : d.Length == 14 && CnpjValido(d);

    private static bool CpfValido(string c)
    {
        if (c.Distinct().Count() == 1) return false;
        int Dig(int len, int pesoIni)
        {
            int soma = 0;
            for (int i = 0; i < len; i++) soma += (c[i] - '0') * (pesoIni - i);
            int r = soma % 11;
            return r < 2 ? 0 : 11 - r;
        }
        return Dig(9, 10) == c[9] - '0' && Dig(10, 11) == c[10] - '0';
    }

    private static bool CnpjValido(string c)
    {
        if (c.Distinct().Count() == 1) return false;
        int[] p1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] p2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int Dig(int[] pesos, int len)
        {
            int soma = 0;
            for (int i = 0; i < len; i++) soma += (c[i] - '0') * pesos[i];
            int r = soma % 11;
            return r < 2 ? 0 : 11 - r;
        }
        return Dig(p1, 12) == c[12] - '0' && Dig(p2, 13) == c[13] - '0';
    }

    private static CorrentistaGravacao ParaGravacao(CorrentistaInputDto d) => new()
    {
        Codigo = d.Codigo,
        RazaoSocial = d.RazaoSocial,
        NomeFantasia = d.NomeFantasia,
        Local = d.Local,
        CnpjCpf = d.CnpjCpf,
        IeRg = d.IeRg,
        IdStatus = d.IdStatus,
        IdCategoria = d.IdCategoria,
        IdNatJuridica = d.IdNatJuridica,
        Observacao = d.Observacao,
        CodigoBarra = d.CodigoBarra,
        EanEntrega = d.EanEntrega,
        EanCobranca = d.EanCobranca,
        Enderecos = (d.Enderecos ?? []).Select(e => new Endereco
        {
            IdCategoria = e.IdCategoria,
            IdUf = e.IdUf,
            IdMunicipio = e.IdMunicipio,
            IdPais = e.IdPais,
            Cep = e.Cep,
            Logradouro = e.Logradouro,
            Numero = e.Numero,
            Complemento = e.Complemento,
            Bairro = e.Bairro,
            Observacao = e.Observacao,
        }).ToList(),
        Contatos = (d.Contatos ?? []).Select(c => new Contato
        {
            IdMeiosContato = c.IdMeiosContato,
            Nome = c.Nome,
            Cargo = c.Cargo,
            MeioContato = c.MeioContato,
            CnpjCpf = c.CnpjCpf,
            Observacao = c.Observacao,
        }).ToList(),
        Cnaes = (d.Cnaes ?? []).ToList(),
        Cliente = d.Cliente is null ? null : new PapelCliente
        {
            IdVendedor = d.Cliente.IdVendedor,
            IdTransportador = d.Cliente.IdTransportador,
            IdFormaPagto = d.Cliente.IdFormaPagto,
            IdFormulaPagto = d.Cliente.IdFormulaPagto,
            IdTabPreco = d.Cliente.IdTabPreco,
            PrazoPagto = d.Cliente.PrazoPagto,
            Referencias = d.Cliente.Referencias,
            LimiteCredito = d.Cliente.LimiteCredito,
            Desconto = d.Cliente.Desconto,
            CodSuframa = d.Cliente.CodSuframa,
            RoteiroEntrega = d.Cliente.RoteiroEntrega,
        },
        Fornecedor = d.Fornecedor is null ? null : new PapelFornecedor
        {
            IdComprador = d.Fornecedor.IdComprador,
            IdTransportador = d.Fornecedor.IdTransportador,
            IdFormaPagto = d.Fornecedor.IdFormaPagto,
            IdFormulaPagto = d.Fornecedor.IdFormulaPagto,
            IdTabPreco = d.Fornecedor.IdTabPreco,
            PrazoPagto = d.Fornecedor.PrazoPagto,
            Referencias = d.Fornecedor.Referencias,
            LimiteCredito = d.Fornecedor.LimiteCredito,
            Desconto = d.Fornecedor.Desconto,
        },
        Vendedor = d.Vendedor is null ? null : new PapelVendedor
        {
            Codigo = d.Vendedor.Codigo,
            IdCategoria = d.Vendedor.IdCategoria,
            IdComissao = d.Vendedor.IdComissao,
            Comissao = d.Vendedor.Comissao,
            LimiteCredito = d.Vendedor.LimiteCredito,
            Observacao = d.Vendedor.Observacao,
        },
        Comprador = d.Comprador is null ? null : new PapelComprador
        {
            Codigo = d.Comprador.Codigo,
            IdCategoria = d.Comprador.IdCategoria,
            IdFuncionario = d.Comprador.IdFuncionario,
            Regiao = d.Comprador.Regiao,
            IdComissao = d.Comprador.IdComissao,
            Comissao = d.Comprador.Comissao,
            LimiteCredito = d.Comprador.LimiteCredito,
            Observacao = d.Comprador.Observacao,
        },
        Transportador = d.Transportador is null ? null : new PapelTransportador
        {
            IdCategoria = d.Transportador.IdCategoria,
            Observacao = d.Transportador.Observacao,
        },
        Meeiro = d.Meeiro is null ? null : new PapelMeeiro
        {
            IdCategoria = d.Meeiro.IdCategoria,
            Observacao = d.Meeiro.Observacao,
        },
        Funcionario = d.Funcionario is null ? null : new PapelFuncionario
        {
            IdCategoria = d.Funcionario.IdCategoria,
            IdUf = d.Funcionario.IdUf,
            Codigo = d.Funcionario.Codigo,
            NomeFantasia = d.Funcionario.NomeFantasia,
            RazaoSocial = d.Funcionario.RazaoSocial,
            Cpf = d.Funcionario.Cpf,
            Rg = d.Funcionario.Rg,
            Cep = d.Funcionario.Cep,
            Logradouro = d.Funcionario.Logradouro,
            Numero = d.Funcionario.Numero,
            Complemento = d.Funcionario.Complemento,
            Bairro = d.Funcionario.Bairro,
            Municipio = d.Funcionario.Municipio,
            Observacao = d.Funcionario.Observacao,
            Referencias = d.Funcionario.Referencias,
        },
    };

    private static CorrentistaDetalheDto Mapear(CorrentistaDetalhe c) => new(
        c.Id, c.Codigo, c.RazaoSocial, c.NomeFantasia, c.Local, c.CnpjCpf, c.IeRg,
        c.IdStatus, c.IdCategoria, c.IdNatJuridica, c.Observacao, c.CodigoBarra, c.EanEntrega, c.EanCobranca,
        c.Enderecos.Select(e => new EnderecoDto(e.Id, e.IdCategoria, e.IdUf, e.IdMunicipio, e.IdPais,
            e.Cep, e.Logradouro, e.Numero, e.Complemento, e.Bairro, e.Observacao)).ToList(),
        c.Contatos.Select(ct => new ContatoDto(ct.Id, ct.IdMeiosContato, ct.Nome, ct.Cargo, ct.MeioContato, ct.CnpjCpf, ct.Observacao)).ToList(),
        c.Cnaes.Select(cn => new CnaeDto(cn.Id, cn.Codigo, cn.Descricao)).ToList(),
        c.Cliente is null ? null : new PapelClienteDto(
            c.Cliente.IdVendedor, c.Cliente.IdTransportador, c.Cliente.IdFormaPagto, c.Cliente.IdFormulaPagto,
            c.Cliente.IdTabPreco, c.Cliente.PrazoPagto, c.Cliente.Referencias, c.Cliente.LimiteCredito, c.Cliente.Desconto,
            c.Cliente.CodSuframa, c.Cliente.RoteiroEntrega, c.Cliente.DataUltVenda, c.Cliente.ValorUltVenda,
            c.Cliente.FatAnual, c.Cliente.BalTresUltAno),
        c.Fornecedor is null ? null : new PapelFornecedorDto(
            c.Fornecedor.IdComprador, c.Fornecedor.IdTransportador, c.Fornecedor.IdFormaPagto, c.Fornecedor.IdFormulaPagto,
            c.Fornecedor.IdTabPreco, c.Fornecedor.PrazoPagto, c.Fornecedor.Referencias, c.Fornecedor.LimiteCredito,
            c.Fornecedor.Desconto, c.Fornecedor.DataUltCompra, c.Fornecedor.ValorUltCompra,
            c.Fornecedor.FatAnual, c.Fornecedor.BalTresUltAno),
        c.Vendedor is null ? null : new PapelVendedorDto(
            c.Vendedor.Codigo, c.Vendedor.IdCategoria, c.Vendedor.IdComissao, c.Vendedor.Comissao,
            c.Vendedor.LimiteCredito, c.Vendedor.Observacao, c.Vendedor.DataUltVenda, c.Vendedor.ValorUltVenda),
        c.Comprador is null ? null : new PapelCompradorDto(
            c.Comprador.Codigo, c.Comprador.IdCategoria, c.Comprador.IdFuncionario, c.Comprador.Regiao,
            c.Comprador.IdComissao, c.Comprador.Comissao, c.Comprador.LimiteCredito, c.Comprador.Observacao,
            c.Comprador.DataUltVenda, c.Comprador.ValorUltVenda),
        c.Transportador is null ? null : new PapelTransportadorDto(c.Transportador.IdCategoria, c.Transportador.Observacao),
        c.Funcionario is null ? null : new PapelFuncionarioDto(
            c.Funcionario.IdCategoria, c.Funcionario.IdUf, c.Funcionario.Codigo, c.Funcionario.NomeFantasia,
            c.Funcionario.RazaoSocial, c.Funcionario.Cpf, c.Funcionario.Rg, c.Funcionario.Cep, c.Funcionario.Logradouro,
            c.Funcionario.Numero, c.Funcionario.Complemento, c.Funcionario.Bairro, c.Funcionario.Municipio,
            c.Funcionario.Observacao, c.Funcionario.Referencias),
        c.Meeiro is null ? null : new PapelMeeiroDto(c.Meeiro.IdCategoria, c.Meeiro.Observacao));
}

using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace SGe.Net.Api.Validation;

/// <summary>
/// Converte os erros crus de model binding / desserialização JSON do ASP.NET Core em mensagens
/// amigáveis em português, no formato { erros: [...] } que o front já consome (extrairErros).
/// Configurado em ApiBehaviorOptions.InvalidModelStateResponseFactory → vale para TODOS os endpoints.
/// Antes o usuário via coisas como "The dto field is required." ou
/// "The JSON value could not be converted to System.String. Path: $.cnpjCpf | LineNumber: 0 ...".
/// </summary>
public static class FriendlyValidation
{
    // Rótulos amigáveis para os campos mais comuns; fallback = nome do campo humanizado (camelCase → "Camel Case").
    private static readonly Dictionary<string, string> Rotulos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cnpjCpf"] = "CNPJ/CPF",
        ["razaoSocial"] = "Razão Social",
        ["nomeFantasia"] = "Nome Fantasia",
        ["inscricaoEstadual"] = "Inscrição Estadual",
        ["idCorrentista"] = "Correntista",
        ["idVendedor"] = "Vendedor/Comprador",
        ["idNatureza1"] = "Natureza de Operação (CFOP)",
        ["idFormaPagto"] = "Forma de Pagamento",
        ["idFormulaPagto"] = "Fórmula de Pagamento",
        ["prazoPagto"] = "Prazo de Pagamento",
        ["precoUnitario"] = "Preço Unitário",
        ["quantidade"] = "Quantidade",
        ["dataPedido"] = "Data do Pedido",
        ["dataVencto"] = "Data de Vencimento",
        ["dataCadastro"] = "Data de Cadastro",
        ["valorOriginal"] = "Valor",
    };

    public static IActionResult Responder(ActionContext context)
    {
        var especificas = new List<string>();  // erros de campo (têm prioridade)
        var genericas = new List<string>();     // "corpo ausente" e afins

        foreach (var (chave, entry) in context.ModelState)
        {
            foreach (var erro in entry.Errors)
            {
                var (corpoAusente, texto) = Traduzir(chave ?? "", erro.ErrorMessage ?? "");
                if (string.IsNullOrWhiteSpace(texto)) continue;
                (corpoAusente ? genericas : especificas).Add(texto);
            }
        }

        // Quando há erro de campo específico (ex.: cnpjCpf inválido), o "corpo ausente" que o framework
        // adiciona junto é ruído — só mostramos o genérico se não houver nada mais preciso.
        var fonte = especificas.Count > 0 ? especificas : genericas;
        var unicas = fonte.Distinct().ToList();
        if (unicas.Count == 0) unicas.Add("Requisição inválida.");

        return new BadRequestObjectResult(new { erros = unicas });
    }

    private static (bool CorpoAusente, string Texto) Traduzir(string chave, string mensagem)
    {
        bool corpoTodo = string.IsNullOrEmpty(chave) || chave == "$";
        string campo = chave.StartsWith("$.", StringComparison.Ordinal) ? chave[2..] : chave;

        // "The dto field is required." / "A non-empty request body is required." → corpo ausente.
        // (param de corpo é camelCase — char inicial minúsculo — vs. propriedade em PascalCase.)
        bool corpoAusente = mensagem.Contains("non-empty request body", StringComparison.OrdinalIgnoreCase)
            || (mensagem.Equals($"The {chave} field is required.", StringComparison.OrdinalIgnoreCase)
                && chave.Length > 0 && char.IsLower(chave[0]));
        if (corpoTodo || corpoAusente)
            return (true, "A requisição está vazia ou o corpo (JSON) não foi enviado.");

        string rotulo = Rotulo(campo);

        // Erro de conversão de tipo / JSON malformado.
        if (mensagem.Contains("could not be converted", StringComparison.OrdinalIgnoreCase)
            || mensagem.Contains("JSON value", StringComparison.OrdinalIgnoreCase)
            || mensagem.Contains("is not a valid", StringComparison.OrdinalIgnoreCase)
            || mensagem.Contains("could not be parsed", StringComparison.OrdinalIgnoreCase))
            return (false, $"O campo \"{rotulo}\" está em um formato inválido.");

        // Campo obrigatório (DataAnnotations ou non-nullable).
        if (mensagem.Contains("is required", StringComparison.OrdinalIgnoreCase))
            return (false, $"O campo \"{rotulo}\" é obrigatório.");

        // Mensagens que já são nossas (em PT, vindas de ValidacaoException/atributos) passam direto.
        return (false, mensagem);
    }

    private static string Rotulo(string campo)
    {
        if (string.IsNullOrWhiteSpace(campo)) return "informado";

        // Pega a folha de um path aninhado: "itens[0].quantidade" → "quantidade".
        string folha = campo;
        int ponto = folha.LastIndexOf('.');
        if (ponto >= 0) folha = folha[(ponto + 1)..];
        int colchete = folha.IndexOf('[');
        if (colchete >= 0) folha = folha[..colchete];

        if (Rotulos.TryGetValue(folha, out var r)) return r;

        // Humaniza camelCase: "nomeFantasia" → "Nome Fantasia".
        var sb = new StringBuilder();
        for (int i = 0; i < folha.Length; i++)
        {
            char c = folha[i];
            if (i > 0 && char.IsUpper(c) && !char.IsUpper(folha[i - 1])) sb.Append(' ');
            sb.Append(i == 0 ? char.ToUpper(c) : c);
        }
        return sb.ToString();
    }
}

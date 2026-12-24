using SGe.Net.Application.Auth;
using SGe.Net.Application.Common;
using SGe.Net.Domain.Common;
using SGe.Net.Domain.Usuarios;
using SGe.Net.Infrastructure.Usuarios;

namespace SGe.Net.Infrastructure.Tests;

public sealed class AuthPasswordTests
{
    [Fact]
    public async Task AlterarSenhaAsync_VerifiesCurrentPasswordAndStoresNewHash()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository(hasher.Hash("senha-atual"));
        var servico = new AuthService(repositorio, hasher);

        bool alterada = await servico.AlterarSenhaAsync(
            "teste", 4, new AlterarSenhaRequest("senha-atual", "senha-nova", "senha-nova"));

        Assert.True(alterada);
        Assert.NotNull(repositorio.HashGravado);
        Assert.True(hasher.Verificar("senha-nova", repositorio.HashGravado));
        Assert.False(hasher.Verificar("senha-atual", repositorio.HashGravado));
    }

    [Fact]
    public async Task AlterarSenhaAsync_RejectsWrongCurrentPassword()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository(hasher.Hash("senha-atual"));
        var servico = new AuthService(repositorio, hasher);

        bool alterada = await servico.AlterarSenhaAsync(
            "teste", 4, new AlterarSenhaRequest("incorreta", "senha-nova", "senha-nova"));

        Assert.False(alterada);
        Assert.Null(repositorio.HashGravado);
    }

    [Fact]
    public async Task AlterarSenhaAsync_AcceptsLegacyCurrentPassword()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository("", "senha-legada");
        var servico = new AuthService(repositorio, hasher);

        bool alterada = await servico.AlterarSenhaAsync(
            "teste", 4, new AlterarSenhaRequest("senha-legada", "senha-nova", "senha-nova"));

        Assert.True(alterada);
        Assert.NotNull(repositorio.HashGravado);
        Assert.True(hasher.Verificar("senha-nova", repositorio.HashGravado));
    }

    [Fact]
    public async Task AlterarSenhaAsync_RejectsMismatchedConfirmation()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository(hasher.Hash("senha-atual"));
        var servico = new AuthService(repositorio, hasher);

        await Assert.ThrowsAsync<ValidacaoException>(() => servico.AlterarSenhaAsync(
            "teste", 4, new AlterarSenhaRequest("senha-atual", "senha-nova", "diferente")));
        Assert.Null(repositorio.HashGravado);
    }

    [Fact]
    public async Task LoginAsync_RejectsCompanyNotAssignedToUser()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository(hasher.Hash("senha-atual"));
        var servico = new AuthService(repositorio, hasher);

        LoginResultado? resultado = await servico.LoginAsync(new LoginRequest("teste", "senha-atual", 99));

        Assert.Null(resultado);
    }

    [Fact]
    public async Task LoginAsync_ReturnsTheAssignedCompany()
    {
        var hasher = new SenhaHasher();
        var repositorio = new FakeUsuarioRepository(hasher.Hash("senha-atual"));
        var servico = new AuthService(repositorio, hasher);

        LoginResultado? resultado = await servico.LoginAsync(new LoginRequest("teste", "senha-atual", 4));

        Assert.NotNull(resultado);
        Assert.Equal(4, resultado.Usuario.IdEmpresa);
    }

    private sealed class FakeUsuarioRepository(string senhaHash, string senhaLegada = "") : IUsuarioRepository
    {
        public string? HashGravado { get; private set; }

        public Task<UsuarioAutenticacao?> ObterParaAutenticacaoAsync(string login, int idEmpresa, CancellationToken ct = default) =>
            Task.FromResult<UsuarioAutenticacao?>(login == "teste"
                ? new UsuarioAutenticacao
                {
                    Id = 7,
                    IdEmpresa = 4,
                    Login = login,
                    IdStatus = UsuarioGravacao.StatusAtivo,
                    SenhaHash = senhaHash,
                    SenhaLegado = senhaLegada,
                }
                : null);

        public Task AtualizarSenhaHashAsync(int idUsuario, string hash, CancellationToken ct = default)
        {
            HashGravado = hash;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PermissaoRotina>> PermissoesAsync(int idUsuario, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PermissaoRotina>>([]);

        public Task<AcessoUsuario> ObterAcessoAsync(int idUsuario, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<PagedResult<UsuarioListItem>> ListarAsync(UsuarioFiltro filtro, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<UsuarioDetalhe?> ObterAsync(int id, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<int> CriarAsync(UsuarioGravacao usuario, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> AtualizarAsync(int id, UsuarioGravacao usuario, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> DefinirAcessoTotalAsync(int id, bool acessoTotal, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> DefinirEmpresaAsync(int id, int idEmpresa, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> InativarAsync(int id, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<bool> LoginExisteAsync(string login, int? idExcluir = null, CancellationToken ct = default) =>
            throw new NotImplementedException();

        public Task<PagedResult<UsuarioListItem>> ListarSemEmpresaAsync(UsuarioFiltro filtro, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }

        public Task<UsuarioDetalhe?> ObterSemEmpresaAsync(int id, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}

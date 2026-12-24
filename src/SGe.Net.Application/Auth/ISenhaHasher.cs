namespace SGe.Net.Application.Auth;

/// <summary>Hash de senha (PBKDF2). Implementado na Infrastructure.</summary>
public interface ISenhaHasher
{
    string Hash(string senha);
    bool Verificar(string senha, string hash);
}

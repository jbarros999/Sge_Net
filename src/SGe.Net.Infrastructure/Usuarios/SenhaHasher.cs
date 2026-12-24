using System.Security.Cryptography;
using SGe.Net.Application.Auth;

namespace SGe.Net.Infrastructure.Usuarios;

/// <summary>
/// Hash de senha PBKDF2 (SHA-256). Formato: <c>pbkdf2.{iteracoes}.{saltB64}.{hashB64}</c>.
/// Sem dependências externas (System.Security.Cryptography).
/// </summary>
public sealed class SenhaHasher : ISenhaHasher
{
    private const int Iteracoes = 100_000;
    private const int TamanhoSalt = 16;
    private const int TamanhoHash = 32;

    public string Hash(string senha)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);
        return $"pbkdf2.{Iteracoes}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string senha, string hash)
    {
        string[] partes = hash.Split('.');
        if (partes.Length != 4 || partes[0] != "pbkdf2") return false;
        if (!int.TryParse(partes[1], out int iteracoes)) return false;

        byte[] salt = Convert.FromBase64String(partes[2]);
        byte[] esperado = Convert.FromBase64String(partes[3]);
        byte[] atual = Rfc2898DeriveBytes.Pbkdf2(senha, salt, iteracoes, HashAlgorithmName.SHA256, esperado.Length);
        return CryptographicOperations.FixedTimeEquals(atual, esperado);
    }
}

using System.Security.Cryptography;
using System.Text;
using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Domain.Emails;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Tokens opacos dos links de e-mail: confirmação aleatória (guardada só como
/// hash) e descadastro assinado com HMAC (DT-24).
/// </summary>
internal sealed class TokensDeEmail : ITokensDeEmail
{
    private const string Separador = ".";
    private readonly byte[] _chaveDeDescadastro;

    public TokensDeEmail(byte[] chaveDeAssinatura)
    {
        ArgumentNullException.ThrowIfNull(chaveDeAssinatura);
        _chaveDeDescadastro = DerivarChave(chaveDeAssinatura);
    }

    public string GerarTokenDeConfirmacao() =>
        Base64Url(RandomNumberGenerator.GetBytes(32));

    public string HashDeConfirmacao(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()));
        return Convert.ToHexStringLower(hash);
    }

    public string GerarTokenDeDescadastro(Guid usuarioId, TipoDeEmail tipo)
    {
        var payload = $"{usuarioId:N}:{(int)tipo}";
        var assinatura = Assinar(payload);
        return $"{payload}{Separador}{assinatura}";
    }

    public bool TentarLerDescadastro(string token, out Guid usuarioId, out TipoDeEmail tipo)
    {
        usuarioId = Guid.Empty;
        tipo = default;

        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        var partes = token.Trim().Split(Separador, StringSplitOptions.None);
        if (partes.Length != 2)
        {
            return false;
        }

        var identificadores = partes[0].Split(':');
        if (identificadores.Length != 2
            || !Guid.TryParseExact(identificadores[0], "N", out var id)
            || !int.TryParse(identificadores[1], out var valorDoTipo)
            || !Enum.IsDefined(typeof(TipoDeEmail), valorDoTipo))
        {
            return false;
        }

        var esperada = Assinar(partes[0]);
        if (esperada.Length != partes[1].Length
            || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(esperada),
                Encoding.ASCII.GetBytes(partes[1])))
        {
            return false;
        }

        usuarioId = id;
        tipo = (TipoDeEmail)valorDoTipo;
        return PreferenciaDeEmail.EhEventoDeRetirada(tipo);
    }

    private string Assinar(string payload)
    {
        using var hmac = new HMACSHA256(_chaveDeDescadastro);
        return Base64Url(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
    }

    private static byte[] DerivarChave(byte[] chaveDeAssinatura) =>
        SHA256.HashData(chaveDeAssinatura.Concat(Encoding.UTF8.GetBytes("email-descadastro")).ToArray());

    private static string Base64Url(byte[] valor) =>
        Convert.ToBase64String(valor).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

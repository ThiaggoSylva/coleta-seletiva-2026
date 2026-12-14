namespace ColetaSeletiva.Application.Acesso.Sessao;

public sealed record LoginEntrada(
    string Identificador,
    string Senha,
    string? Codigo = null,
    string? CodigoTotp = null,
    string? CodigoSegundoFator = null,
    string? CodigoRecuperacao = null,
    string? RecoveryCode = null,
    string? TokenSegundoFator = null,
    string? Totp = null,
    string? Otp = null,
    string? CodigoOtp = null,
    string? Recovery = null,
    string? CodigoDeRecuperacao = null)
{
    public string? ObterCodigoSegundoFator() =>
        new[] { Codigo, CodigoTotp, CodigoSegundoFator, TokenSegundoFator, Totp, Otp, CodigoOtp }
            .FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor))?.Trim();

    public string? ObterCodigoRecuperacao() =>
        new[] { CodigoRecuperacao, RecoveryCode, Recovery, CodigoDeRecuperacao }
            .FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor))?.Trim();
}

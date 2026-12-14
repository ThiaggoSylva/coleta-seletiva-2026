namespace ColetaSeletiva.Application.Acesso.Sessao;

public sealed record LoginEntrada(
    string Identificador,
    string Senha,
    string? Codigo = null,
    string? CodigoTotp = null,
    string? CodigoSegundoFator = null,
    string? CodigoRecuperacao = null,
    string? RecoveryCode = null,
    string? TokenSegundoFator = null)
{
    public string? ObterCodigoSegundoFator() =>
        new[] { Codigo, CodigoTotp, CodigoSegundoFator, TokenSegundoFator }
            .FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor))?.Trim();

    public string? ObterCodigoRecuperacao() =>
        new[] { CodigoRecuperacao, RecoveryCode }
            .FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor))?.Trim();
}

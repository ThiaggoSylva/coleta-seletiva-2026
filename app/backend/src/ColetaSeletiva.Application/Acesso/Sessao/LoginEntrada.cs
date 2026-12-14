namespace ColetaSeletiva.Application.Acesso.Sessao;

public sealed record LoginEntrada(
    string Identificador,
    string Senha,
    string? Codigo = null,
    string? CodigoRecuperacao = null)
{
    public string? ObterCodigoSegundoFator() => Codigo?.Trim();

    public string? ObterCodigoRecuperacao() => CodigoRecuperacao?.Trim();
}

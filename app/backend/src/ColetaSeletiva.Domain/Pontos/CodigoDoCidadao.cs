namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Código pessoal do cidadão, usado pelo Operador no recebimento em ponto (RF-06; DT-47).
/// Não contém dado pessoal e não é credencial de autenticação.
/// </summary>
public sealed class CodigoDoCidadao
{
    public const int CodigoMaxLength = 16;

    private CodigoDoCidadao()
    {
    }

    private CodigoDoCidadao(
        Guid id,
        Guid cidadaoId,
        string codigo,
        bool ativo,
        DateTimeOffset geradoEmUtc)
    {
        Id = id;
        CidadaoId = cidadaoId;
        Codigo = codigo;
        Ativo = ativo;
        GeradoEmUtc = geradoEmUtc;
    }

    public Guid Id { get; private set; }

    public Guid CidadaoId { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public bool Ativo { get; private set; }

    public DateTimeOffset GeradoEmUtc { get; private set; }

    public static CodigoDoCidadao Criar(
        Guid cidadaoId,
        string codigo,
        DateTimeOffset geradoEmUtc)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);
        var codigoNormalizado = codigo.Trim().ToUpperInvariant();

        if (codigoNormalizado.Length > CodigoMaxLength)
        {
            throw new ArgumentException(
                $"O código deve ter no máximo {CodigoMaxLength} caracteres.",
                nameof(codigo));
        }

        return new CodigoDoCidadao(
            Guid.NewGuid(),
            cidadaoId,
            codigoNormalizado,
            ativo: true,
            geradoEmUtc.ToUniversalTime());
    }

    public void Desativar() => Ativo = false;
}

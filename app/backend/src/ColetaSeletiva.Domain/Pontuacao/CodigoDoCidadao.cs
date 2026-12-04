namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>
/// Código pessoal opaco do cidadão (RF-06; DT-34). Gerado pelo servidor em
/// Crockford Base32 com dígito verificador, único e sem dado pessoal. A
/// regeneração invalida o código anterior e o código nunca autentica.
/// </summary>
public sealed class CodigoDoCidadao
{
    private CodigoDoCidadao()
    {
    }

    private CodigoDoCidadao(Guid id, Guid cidadaoId, string codigo, DateTimeOffset agora)
    {
        Id = id;
        CidadaoId = cidadaoId;
        Codigo = codigo;
        Ativo = true;
        CriadoEmUtc = agora.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid CidadaoId { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public bool Ativo { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public DateTimeOffset? InvalidadoEmUtc { get; private set; }

    public static CodigoDoCidadao Gerar(Guid cidadaoId, DateTimeOffset agora)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

        return new CodigoDoCidadao(Guid.NewGuid(), cidadaoId, CodigoCrockford.Gerar(), agora);
    }

    /// <summary>Invalida o código por regeneração; o registro permanece para histórico.</summary>
    public void Invalidar(DateTimeOffset agora)
    {
        if (!Ativo)
        {
            return;
        }

        Ativo = false;
        InvalidadoEmUtc = agora.ToUniversalTime();
    }
}

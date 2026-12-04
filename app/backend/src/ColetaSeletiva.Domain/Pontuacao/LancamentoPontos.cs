namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>Tipo do lançamento no livro-razão de pontos (DT-25).</summary>
public enum TipoLancamentoPontos
{
    Credito,
    Correcao,
    Pendencia,
}

/// <summary>
/// Lançamento append-only do livro-razão de pontos (RF-05, RF-08; RN-01–RN-03; DT-25).
/// Nunca é editado nem apagado: correções são lançamentos compensatórios.
/// </summary>
public sealed class LancamentoPontos
{
    public const int MotivoMaxLength = 500;

    private LancamentoPontos()
    {
    }

    private LancamentoPontos(
        Guid id,
        Guid cidadaoId,
        Guid organizacaoId,
        Guid? registroVolumeId,
        TipoLancamentoPontos tipo,
        int pontos,
        decimal? fatorCopiado,
        DateTimeOffset ocorridoEmUtc,
        string? motivo)
    {
        Id = id;
        CidadaoId = cidadaoId;
        OrganizacaoId = organizacaoId;
        RegistroVolumeId = registroVolumeId;
        Tipo = tipo;
        Pontos = pontos;
        FatorCopiado = fatorCopiado;
        OcorridoEmUtc = ocorridoEmUtc.ToUniversalTime();
        CriadoEmUtc = OcorridoEmUtc;
        Motivo = motivo;
    }

    public Guid Id { get; private set; }

    public Guid CidadaoId { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    /// <summary>Registro de volume que originou o lançamento; nulo em pendência sem origem.</summary>
    public Guid? RegistroVolumeId { get; private set; }

    public TipoLancamentoPontos Tipo { get; private set; }

    /// <summary>Pontos com sinal: negativo em correção que reduz o acumulado.</summary>
    public int Pontos { get; private set; }

    public decimal? FatorCopiado { get; private set; }

    public DateTimeOffset OcorridoEmUtc { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public string? Motivo { get; private set; }

    public bool AfetaAcumulado => Tipo is TipoLancamentoPontos.Credito
        or TipoLancamentoPontos.Correcao;

    /// <summary>
    /// Credita os pontos de um registro de volume: <c>piso(quantidade × fator)</c>
    /// em inteiros, com o fator copiado (RN-01).
    /// </summary>
    public static LancamentoPontos Creditar(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        decimal fator,
        decimal quantidade,
        DateTimeOffset ocorridoEmUtc)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

        ValidarOrganizacaoEVolume(organizacaoId, registroVolumeId);

        if (fator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fator), fator, "O fator deve ser positivo.");
        }

        if (quantidade <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                quantidade,
                "A quantidade deve ser positiva.");
        }

        var pontos = (int)decimal.Floor(quantidade * fator);
        if (pontos <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                quantidade,
                "O crédito calculado deve ser maior que zero.");
        }

        return new LancamentoPontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            TipoLancamentoPontos.Credito,
            pontos,
            fator,
            ocorridoEmUtc,
            motivo: null);
    }

    /// <summary>Lançamento compensatório de uma correção de volume (RF-08; RN-02).</summary>
    public static LancamentoPontos Corrigir(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        int diferenca,
        string motivo,
        DateTimeOffset ocorridoEmUtc)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

        ValidarOrganizacaoEVolume(organizacaoId, registroVolumeId);

        if (diferenca == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(diferenca),
                diferenca,
                "A correção deve ter diferença diferente de zero.");
        }

        return new LancamentoPontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            TipoLancamentoPontos.Correcao,
            diferenca,
            fatorCopiado: null,
            ocorridoEmUtc,
            NormalizarMotivo(motivo));
    }

    /// <summary>
    /// Excedente que não pôde ser descontado porque o saldo ficaria negativo
    /// (RN-02). Não afeta o acumulado nem o saldo.
    /// </summary>
    public static LancamentoPontos RegistrarPendencia(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        int excedente,
        string motivo,
        DateTimeOffset ocorridoEmUtc)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

        ValidarOrganizacaoEVolume(organizacaoId, registroVolumeId);

        if (excedente >= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(excedente),
                excedente,
                "A pendência representa um excedente negativo de pontos.");
        }

        return new LancamentoPontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            TipoLancamentoPontos.Pendencia,
            excedente,
            fatorCopiado: null,
            ocorridoEmUtc,
            NormalizarMotivo(motivo));
    }

    private static void ValidarOrganizacaoEVolume(Guid organizacaoId, Guid registroVolumeId)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException("A organização é obrigatória.", nameof(organizacaoId));
        }

        if (registroVolumeId == Guid.Empty)
        {
            throw new ArgumentException(
                "O registro de volume é obrigatório.",
                nameof(registroVolumeId));
        }
    }

    private static string NormalizarMotivo(string motivo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        var normalizado = motivo.Trim();

        if (normalizado.Length > MotivoMaxLength)
        {
            throw new ArgumentException(
                $"O motivo deve ter no máximo {MotivoMaxLength} caracteres.",
                nameof(motivo));
        }

        return normalizado;
    }
}

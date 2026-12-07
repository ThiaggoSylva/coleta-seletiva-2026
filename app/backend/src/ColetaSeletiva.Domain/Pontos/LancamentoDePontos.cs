using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Tipo de lançamento do extrato de pontos (RN-02).
/// </summary>
public enum TipoLancamentoDePontos
{
    Credito,
    Correcao,
    Pendencia,
}

/// <summary>
/// Lançamento append-only do extrato de pontos (RF-05, RF-08; RN-02; DT-45).
/// Correções nunca alteram o lançamento original: criam um novo lançamento.
/// </summary>
public sealed class LancamentoDePontos : IEntidadeDaOrganizacao
{
    public const int MotivoMaxLength = 500;

    private LancamentoDePontos()
    {
    }

    private LancamentoDePontos(
        Guid id,
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        decimal fator,
        int pontos,
        TipoLancamentoDePontos tipo,
        DateTimeOffset ocorridoEmUtc,
        string? motivo)
    {
        Id = id;
        CidadaoId = cidadaoId;
        OrganizacaoId = organizacaoId;
        RegistroVolumeId = registroVolumeId;
        Fator = fator;
        Pontos = pontos;
        Tipo = tipo;
        OcorridoEmUtc = ocorridoEmUtc;
        Motivo = motivo;
    }

    public Guid Id { get; private set; }

    public Guid CidadaoId { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid RegistroVolumeId { get; private set; }

    /// <summary>Fator copiado no lançamento; mudanças posteriores não o alteram.</summary>
    public decimal Fator { get; private set; }

    public int Pontos { get; private set; }

    public TipoLancamentoDePontos Tipo { get; private set; }

    public DateTimeOffset OcorridoEmUtc { get; private set; }

    public string? Motivo { get; private set; }

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(
                nameof(value),
                "A organização do lançamento de pontos é obrigatória.");
    }

    public static LancamentoDePontos CriarCredito(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        decimal quantidade,
        decimal fator,
        DateTimeOffset ocorridoEmUtc)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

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

        var pontos = CalculoDePontos.Calcular(quantidade, fator);

        return new LancamentoDePontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            decimal.Round(fator, 3),
            pontos,
            TipoLancamentoDePontos.Credito,
            ocorridoEmUtc.ToUniversalTime(),
            motivo: null);
    }

    public static LancamentoDePontos CriarCorrecao(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        int pontos,
        decimal fator,
        DateTimeOffset ocorridoEmUtc,
        string motivo)
    {
        ValidarAjuste(cidadaoId, organizacaoId, registroVolumeId, pontos, fator, motivo);

        return new LancamentoDePontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            decimal.Round(fator, 3),
            pontos,
            TipoLancamentoDePontos.Correcao,
            ocorridoEmUtc.ToUniversalTime(),
            motivo.Trim());
    }

    public static LancamentoDePontos CriarPendencia(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        int pontos,
        decimal fator,
        DateTimeOffset ocorridoEmUtc,
        string motivo)
    {
        if (pontos <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontos),
                pontos,
                "A pendência deve ter pontos positivos.");
        }

        ValidarAjuste(cidadaoId, organizacaoId, registroVolumeId, pontos, fator, motivo);

        return new LancamentoDePontos(
            Guid.NewGuid(),
            cidadaoId,
            organizacaoId,
            registroVolumeId,
            decimal.Round(fator, 3),
            pontos,
            TipoLancamentoDePontos.Pendencia,
            ocorridoEmUtc.ToUniversalTime(),
            motivo.Trim());
    }

    private static void ValidarAjuste(
        Guid cidadaoId,
        Guid organizacaoId,
        Guid registroVolumeId,
        int pontos,
        decimal fator,
        string motivo)
    {
        if (cidadaoId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(cidadaoId));
        }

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

        if (fator < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fator),
                fator,
                "O fator de pontos não pode ser negativo.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(motivo);
        if (motivo.Trim().Length > MotivoMaxLength)
        {
            throw new ArgumentException(
                $"O motivo deve ter no máximo {MotivoMaxLength} caracteres.",
                nameof(motivo));
        }
    }
}

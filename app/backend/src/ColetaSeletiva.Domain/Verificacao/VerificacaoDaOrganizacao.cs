namespace ColetaSeletiva.Domain.Verificacao;

/// <summary>Estados de verificação de organização (RF-21; RN-10; DT-32).</summary>
public enum EstadoDeVerificacao
{
    NaoVerificada,
    EmAnalise,
    Verificada,
    Rejeitada,
}

/// <summary>
/// Registro append-only de uma decisão de verificação. O estado atual da organização é o
/// da última decisão; nada é apagado nem editado (RF-21; RN-10; DT-32).
/// </summary>
public sealed class VerificacaoDaOrganizacao
{
    public const int MotivoMaxLength = 500;

    private VerificacaoDaOrganizacao()
    {
    }

    private VerificacaoDaOrganizacao(
        Guid id,
        Guid organizacaoId,
        EstadoDeVerificacao estado,
        string? motivo,
        Guid atorUsuarioId,
        DateTimeOffset ocorridoEmUtc)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Estado = estado;
        Motivo = motivo;
        AtorUsuarioId = atorUsuarioId;
        OcorridoEmUtc = ocorridoEmUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public EstadoDeVerificacao Estado { get; private set; }

    public string? Motivo { get; private set; }

    public Guid AtorUsuarioId { get; private set; }

    public DateTimeOffset OcorridoEmUtc { get; private set; }

    public static VerificacaoDaOrganizacao Criar(
        Guid organizacaoId,
        EstadoDeVerificacao estado,
        string? motivo,
        Guid atorUsuarioId,
        DateTimeOffset ocorridoEmUtc)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException("A organização é obrigatória.", nameof(organizacaoId));
        }

        if (atorUsuarioId == Guid.Empty)
        {
            throw new ArgumentException("O ator é obrigatório.", nameof(atorUsuarioId));
        }

        if (!Enum.IsDefined(estado))
        {
            throw new ArgumentOutOfRangeException(nameof(estado), estado, "Estado inválido.");
        }

        var motivoNormalizado = NormalizarMotivo(motivo, estado);

        return new VerificacaoDaOrganizacao(
            Guid.NewGuid(),
            organizacaoId,
            estado,
            motivoNormalizado,
            atorUsuarioId,
            ocorridoEmUtc);
    }

    /// <summary>
    /// Valida a transição a partir do estado atual. Rejeição e revogação exigem motivo
    /// (RF-21; RN-10; DT-32).
    /// </summary>
    public static void ValidarTransicao(
        EstadoDeVerificacao atual,
        EstadoDeVerificacao novo,
        string? motivo)
    {
        if (!Enum.IsDefined(novo))
        {
            throw new ArgumentOutOfRangeException(nameof(novo), novo, "Estado inválido.");
        }

        if (novo == atual)
        {
            throw new InvalidOperationException("A organização já está nesse estado.");
        }

        var permitida = (atual, novo) switch
        {
            (EstadoDeVerificacao.NaoVerificada, EstadoDeVerificacao.EmAnalise) => true,
            (EstadoDeVerificacao.Rejeitada, EstadoDeVerificacao.EmAnalise) => true,
            (EstadoDeVerificacao.EmAnalise, EstadoDeVerificacao.Verificada) => true,
            (EstadoDeVerificacao.EmAnalise, EstadoDeVerificacao.Rejeitada) => true,
            (EstadoDeVerificacao.Verificada, EstadoDeVerificacao.NaoVerificada) => true,
            _ => false,
        };

        if (!permitida)
        {
            throw new InvalidOperationException(
                $"Não é possível mudar a verificação de {atual} para {novo}.");
        }

        _ = NormalizarMotivo(motivo, novo);
    }

    private static string? NormalizarMotivo(string? motivo, EstadoDeVerificacao estado)
    {
        var exigeMotivo = estado is EstadoDeVerificacao.Rejeitada
            or EstadoDeVerificacao.NaoVerificada;

        if (string.IsNullOrWhiteSpace(motivo))
        {
            if (exigeMotivo)
            {
                throw new ArgumentException("O motivo é obrigatório.", nameof(motivo));
            }

            return null;
        }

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

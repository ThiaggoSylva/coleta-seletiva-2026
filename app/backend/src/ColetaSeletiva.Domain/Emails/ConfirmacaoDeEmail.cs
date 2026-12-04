namespace ColetaSeletiva.Domain.Emails;

/// <summary>
/// Pedido de confirmação de e-mail. O token é opaco e armazenado apenas como
/// hash SHA-256, nunca em claro (RF-01; DT-24).
/// </summary>
public sealed class ConfirmacaoDeEmail
{
    public const int HashMaxLength = 64;

    private ConfirmacaoDeEmail()
    {
    }

    private ConfirmacaoDeEmail(
        Guid id,
        Guid usuarioId,
        string tokenHash,
        DateTimeOffset expiraEmUtc,
        DateTimeOffset criadaEmUtc)
    {
        Id = id;
        UsuarioId = usuarioId;
        TokenHash = tokenHash;
        ExpiraEmUtc = expiraEmUtc.ToUniversalTime();
        CriadaEmUtc = criadaEmUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid UsuarioId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset ExpiraEmUtc { get; private set; }

    public DateTimeOffset? ConfirmadaEmUtc { get; private set; }

    public DateTimeOffset? InvalidadaEmUtc { get; private set; }

    public DateTimeOffset CriadaEmUtc { get; private set; }

    public bool Pendente => ConfirmadaEmUtc is null && InvalidadaEmUtc is null;

    public static ConfirmacaoDeEmail Criar(
        Guid usuarioId,
        string tokenHash,
        DateTimeOffset expiraEmUtc,
        DateTimeOffset criadaEmUtc)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(usuarioId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        if (tokenHash.Length > HashMaxLength)
        {
            throw new ArgumentException(
                $"O hash do token deve ter no máximo {HashMaxLength} caracteres.",
                nameof(tokenHash));
        }

        if (expiraEmUtc <= criadaEmUtc)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expiraEmUtc),
                expiraEmUtc,
                "A expiração deve ser posterior à criação.");
        }

        return new ConfirmacaoDeEmail(Guid.NewGuid(), usuarioId, tokenHash, expiraEmUtc, criadaEmUtc);
    }

    public bool Expirou(DateTimeOffset agoraUtc) => ExpiraEmUtc <= agoraUtc.ToUniversalTime();

    public void Confirmar(DateTimeOffset agoraUtc)
    {
        if (!Pendente)
        {
            throw new InvalidOperationException("A confirmação já foi finalizada.");
        }

        ConfirmadaEmUtc = agoraUtc.ToUniversalTime();
    }

    public void Invalidar(DateTimeOffset agoraUtc)
    {
        if (!Pendente)
        {
            return;
        }

        InvalidadaEmUtc = agoraUtc.ToUniversalTime();
    }
}

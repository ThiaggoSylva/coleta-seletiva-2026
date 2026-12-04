namespace ColetaSeletiva.Domain.Emails;

/// <summary>
/// Mensagem de e-mail persistida antes do envio (outbox), para que a falha de
/// envio nunca altere o estado da solicitação (RF-02; RNF-04; DT-24).
/// </summary>
public sealed class MensagemEmail
{
    public const int DestinatarioMaxLength = 256;
    public const int AssuntoMaxLength = 200;
    public const int CorpoMaxLength = 8000;
    public const int ErroMaxLength = 500;
    public const int ChaveDeIdempotenciaMaxLength = 120;

    private MensagemEmail()
    {
    }

    private MensagemEmail(
        Guid id,
        Guid usuarioId,
        string destinatario,
        TipoDeEmail tipo,
        Guid referenciaId,
        string chaveDeIdempotencia,
        string assunto,
        string corpoTexto,
        string corpoHtml,
        DateTimeOffset criadaEmUtc)
    {
        Id = id;
        UsuarioId = usuarioId;
        Destinatario = destinatario;
        Tipo = tipo;
        ReferenciaId = referenciaId;
        ChaveDeIdempotencia = chaveDeIdempotencia;
        Assunto = assunto;
        CorpoTexto = corpoTexto;
        CorpoHtml = corpoHtml;
        Estado = EstadoDaMensagem.Pendente;
        CriadaEmUtc = criadaEmUtc.ToUniversalTime();
        ProximaTentativaEmUtc = CriadaEmUtc;
    }

    public Guid Id { get; private set; }

    public Guid UsuarioId { get; private set; }

    public string Destinatario { get; private set; } = string.Empty;

    public TipoDeEmail Tipo { get; private set; }

    /// <summary>Solicitação ou confirmação que originou a mensagem.</summary>
    public Guid ReferenciaId { get; private set; }

    /// <summary>
    /// Chave estável por evento e referência, garantindo que reprocessar o
    /// mesmo evento não duplique e-mails (RNF-04).
    /// </summary>
    public string ChaveDeIdempotencia { get; private set; } = string.Empty;

    public string Assunto { get; private set; } = string.Empty;

    public string CorpoTexto { get; private set; } = string.Empty;

    public string CorpoHtml { get; private set; } = string.Empty;

    public EstadoDaMensagem Estado { get; private set; }

    public int Tentativas { get; private set; }

    public DateTimeOffset ProximaTentativaEmUtc { get; private set; }

    public DateTimeOffset? EnviadaEmUtc { get; private set; }

    public string? UltimoErro { get; private set; }

    public DateTimeOffset CriadaEmUtc { get; private set; }

    public static MensagemEmail Criar(
        Guid usuarioId,
        string destinatario,
        TipoDeEmail tipo,
        Guid referenciaId,
        string chaveDeIdempotencia,
        string assunto,
        string corpoTexto,
        string corpoHtml,
        DateTimeOffset criadaEmUtc)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O destinatário é obrigatório.", nameof(usuarioId));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(destinatario);
        ArgumentException.ThrowIfNullOrWhiteSpace(chaveDeIdempotencia);
        ArgumentException.ThrowIfNullOrWhiteSpace(assunto);
        ArgumentException.ThrowIfNullOrWhiteSpace(corpoTexto);

        var destinatarioNormalizado = destinatario.Trim().ToLowerInvariant();
        if (destinatarioNormalizado.Length > DestinatarioMaxLength)
        {
            throw new ArgumentException(
                $"O destinatário deve ter no máximo {DestinatarioMaxLength} caracteres.",
                nameof(destinatario));
        }

        var assuntoNormalizado = assunto.Trim();
        if (assuntoNormalizado.Length > AssuntoMaxLength)
        {
            throw new ArgumentException(
                $"O assunto deve ter no máximo {AssuntoMaxLength} caracteres.",
                nameof(assunto));
        }

        if (corpoTexto.Length > CorpoMaxLength || corpoHtml.Length > CorpoMaxLength)
        {
            throw new ArgumentException(
                $"O corpo deve ter no máximo {CorpoMaxLength} caracteres.",
                nameof(corpoTexto));
        }

        var chave = chaveDeIdempotencia.Trim();
        if (chave.Length > ChaveDeIdempotenciaMaxLength)
        {
            throw new ArgumentException(
                $"A chave deve ter no máximo {ChaveDeIdempotenciaMaxLength} caracteres.",
                nameof(chaveDeIdempotencia));
        }

        return new MensagemEmail(
            Guid.NewGuid(),
            usuarioId,
            destinatarioNormalizado,
            tipo,
            referenciaId,
            chave,
            assuntoNormalizado,
            corpoTexto,
            corpoHtml,
            criadaEmUtc);
    }

    public void RegistrarEnvio(DateTimeOffset enviadaEmUtc)
    {
        Estado = EstadoDaMensagem.Enviada;
        EnviadaEmUtc = enviadaEmUtc.ToUniversalTime();
        UltimoErro = null;
    }

    /// <summary>
    /// Registra a falha e agenda nova tentativa; ao atingir o limite a mensagem
    /// fica em erro visível, sem ser perdida (DT-24).
    /// </summary>
    public void RegistrarFalha(string erro, int maximoDeTentativas, DateTimeOffset agoraUtc, TimeSpan espera)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(erro);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximoDeTentativas);

        Tentativas++;
        UltimoErro = erro.Length > ErroMaxLength ? erro[..ErroMaxLength] : erro;
        Estado = Tentativas >= maximoDeTentativas ? EstadoDaMensagem.Erro : EstadoDaMensagem.Pendente;
        ProximaTentativaEmUtc = agoraUtc.ToUniversalTime() + espera;
    }

    public bool PodeReenviar(DateTimeOffset agoraUtc) =>
        Estado == EstadoDaMensagem.Pendente && ProximaTentativaEmUtc <= agoraUtc.ToUniversalTime();
}

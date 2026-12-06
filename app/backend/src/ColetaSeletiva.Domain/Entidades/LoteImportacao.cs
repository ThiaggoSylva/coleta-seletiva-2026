namespace ColetaSeletiva.Domain.Entidades;

/// <summary>
/// Lote de importação de pontos (DT-43). Imutável: guarda a origem do arquivo,
/// o ator e as contagens; o binário não é persistido.
/// </summary>
public sealed class LoteImportacao : IEntidadeDaOrganizacao
{
    public const int NomeMaxLength = 260;
    public const int HashMaxLength = 128;
    public const int AvisosMaxLength = 2000;

    private LoteImportacao()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public FonteImportacao Fonte { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public long TamanhoBytes { get; private set; }

    public string Hash { get; private set; } = string.Empty;

    public Guid? AtorUsuarioId { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public int TotalLinhas { get; private set; }

    public int CandidatosCriados { get; private set; }

    public int Duplicados { get; private set; }

    public int ComPendenciaDeTipo { get; private set; }

    public string? Avisos { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(nameof(value), "A organização do lote é obrigatória.");
    }

    public static LoteImportacao Criar(
        FonteImportacao fonte,
        string nome,
        long tamanhoBytes,
        string hash,
        Guid? atorUsuarioId,
        int totalLinhas,
        int candidatosCriados,
        int duplicados,
        int comPendenciaDeTipo,
        string? avisos,
        DateTimeOffset agora)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("O nome do arquivo é obrigatório.", nameof(nome));
        }

        if (tamanhoBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tamanhoBytes), tamanhoBytes, "O tamanho não pode ser negativo.");
        }

        if (string.IsNullOrWhiteSpace(hash))
        {
            throw new ArgumentException("O hash do arquivo é obrigatório.", nameof(hash));
        }

        if (totalLinhas < 0 || candidatosCriados < 0 || duplicados < 0 || comPendenciaDeTipo < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalLinhas), "As contagens não podem ser negativas.");
        }

        var nomeNormalizado = nome.Trim();
        if (nomeNormalizado.Length > NomeMaxLength)
        {
            throw new ArgumentException($"O nome deve ter no máximo {NomeMaxLength} caracteres.", nameof(nome));
        }

        var hashNormalizado = hash.Trim();
        if (hashNormalizado.Length > HashMaxLength)
        {
            throw new ArgumentException($"O hash deve ter no máximo {HashMaxLength} caracteres.", nameof(hash));
        }

        string? avisosNormalizados = null;
        if (!string.IsNullOrWhiteSpace(avisos))
        {
            avisosNormalizados = avisos.Trim();
            if (avisosNormalizados.Length > AvisosMaxLength)
            {
                throw new ArgumentException($"Os avisos devem ter no máximo {AvisosMaxLength} caracteres.", nameof(avisos));
            }
        }

        return new LoteImportacao
        {
            Id = Guid.NewGuid(),
            Fonte = fonte,
            Nome = nomeNormalizado,
            TamanhoBytes = tamanhoBytes,
            Hash = hashNormalizado,
            AtorUsuarioId = atorUsuarioId,
            CriadoEmUtc = agora.ToUniversalTime(),
            TotalLinhas = totalLinhas,
            CandidatosCriados = candidatosCriados,
            Duplicados = duplicados,
            ComPendenciaDeTipo = comPendenciaDeTipo,
            Avisos = avisosNormalizados,
        };
    }
}
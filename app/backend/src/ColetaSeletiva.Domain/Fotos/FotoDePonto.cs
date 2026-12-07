using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Fotos;

/// <summary>
/// Ciclo de vida da foto de um ponto de coleta (RF-09, RF-10; DT-49).
/// Somente <see cref="EstadoDaFoto.Aprovada"/> é servida publicamente.
/// </summary>
public enum EstadoDaFoto
{
    Pendente,
    Aprovada,
    Rejeitada,
    Removida,
}

/// <summary>
/// Metadados da foto de um ponto. O arquivo vive em pasta configurada fora de
/// <c>wwwroot</c> e é referenciado apenas pelo nome opaco gerado pelo servidor
/// (RF-09, RF-10; DT-48; DT-49). A remoção é lógica para preservar a auditoria
/// e retirar a foto do público imediatamente.
/// </summary>
public sealed class FotoDePonto : IEntidadeDaOrganizacao
{
    public const int NomeDoArquivoMaxLength = 80;
    public const int TipoConteudoMaxLength = 40;
    public const int HashLength = 64;
    public const int MotivoMaxLength = 500;

    private FotoDePonto()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid PontoColetaId { get; private set; }

    /// <summary>Nome opaco do arquivo, gerado pelo servidor; nunca o nome enviado.</summary>
    public string NomeDoArquivo { get; private set; } = string.Empty;

    public string TipoConteudo { get; private set; } = string.Empty;

    public long TamanhoBytes { get; private set; }

    public int Largura { get; private set; }

    public int Altura { get; private set; }

    /// <summary>SHA-256 do arquivo normalizado, usado contra duplicata idêntica.</summary>
    public string Hash { get; private set; } = string.Empty;

    public EstadoDaFoto Estado { get; private set; }

    public string? Motivo { get; private set; }

    public Guid AutorUsuarioId { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public DateTimeOffset? DecididoEmUtc { get; private set; }

    public Guid? DecididoPorUsuarioId { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(
                nameof(value),
                "A organização da foto é obrigatória.");
    }

    public bool EstaPublica() => Estado == EstadoDaFoto.Aprovada;

    public static FotoDePonto CriarPendente(
        Guid organizacaoId,
        Guid pontoColetaId,
        string nomeDoArquivo,
        string tipoConteudo,
        long tamanhoBytes,
        int largura,
        int altura,
        string hash,
        Guid autorUsuarioId,
        DateTimeOffset agora)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException("A organização é obrigatória.", nameof(organizacaoId));
        }

        if (pontoColetaId == Guid.Empty)
        {
            throw new ArgumentException("O ponto é obrigatório.", nameof(pontoColetaId));
        }

        if (autorUsuarioId == Guid.Empty)
        {
            throw new ArgumentException("O autor é obrigatório.", nameof(autorUsuarioId));
        }

        if (tamanhoBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tamanhoBytes),
                tamanhoBytes,
                "O tamanho do arquivo deve ser positivo.");
        }

        if (largura <= 0 || altura <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(largura),
                largura,
                "As dimensões da imagem devem ser positivas.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(nomeDoArquivo);
        ArgumentException.ThrowIfNullOrWhiteSpace(tipoConteudo);
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);

        if (nomeDoArquivo.Length > NomeDoArquivoMaxLength)
        {
            throw new ArgumentException(
                $"O nome do arquivo deve ter no máximo {NomeDoArquivoMaxLength} caracteres.",
                nameof(nomeDoArquivo));
        }

        if (tipoConteudo.Length > TipoConteudoMaxLength)
        {
            throw new ArgumentException(
                $"O tipo de conteúdo deve ter no máximo {TipoConteudoMaxLength} caracteres.",
                nameof(tipoConteudo));
        }

        var hashNormalizado = hash.Trim().ToLowerInvariant();
        if (hashNormalizado.Length != HashLength)
        {
            throw new ArgumentException(
                $"O hash deve ter {HashLength} caracteres.",
                nameof(hash));
        }

        return new FotoDePonto
        {
            Id = Guid.NewGuid(),
            OrganizacaoId = organizacaoId,
            PontoColetaId = pontoColetaId,
            NomeDoArquivo = nomeDoArquivo.Trim(),
            TipoConteudo = tipoConteudo.Trim().ToLowerInvariant(),
            TamanhoBytes = tamanhoBytes,
            Largura = largura,
            Altura = altura,
            Hash = hashNormalizado,
            Estado = EstadoDaFoto.Pendente,
            AutorUsuarioId = autorUsuarioId,
            CriadoEmUtc = agora.ToUniversalTime(),
        };
    }

    /// <summary>Somente foto pendente pode ser aprovada (RF-09; DT-49).</summary>
    public void Aprovar(Guid atorUsuarioId, DateTimeOffset agora)
    {
        ExigirPendente("aprovar");
        ExigirAtor(atorUsuarioId);

        Estado = EstadoDaFoto.Aprovada;
        Motivo = null;
        RegistrarDecisao(atorUsuarioId, agora);
    }

    /// <summary>Somente foto pendente pode ser rejeitada, sempre com motivo (RF-10; DT-49).</summary>
    public void Rejeitar(string motivo, Guid atorUsuarioId, DateTimeOffset agora)
    {
        ExigirPendente("rejeitar");
        ExigirAtor(atorUsuarioId);

        var motivoNormalizado = NormalizarMotivo(motivo);

        Estado = EstadoDaFoto.Rejeitada;
        Motivo = motivoNormalizado;
        RegistrarDecisao(atorUsuarioId, agora);
    }

    /// <summary>
    /// Remoção lógica de foto aprovada; o público deixa de vê-la imediatamente e o
    /// registro permanece para auditoria (RF-10; DT-49).
    /// </summary>
    public void Remover(string motivo, Guid atorUsuarioId, DateTimeOffset agora)
    {
        if (Estado != EstadoDaFoto.Aprovada)
        {
            throw new InvalidOperationException(
                "Somente foto aprovada pode ser removida.");
        }

        ExigirAtor(atorUsuarioId);

        var motivoNormalizado = NormalizarMotivo(motivo);

        Estado = EstadoDaFoto.Removida;
        Motivo = motivoNormalizado;
        RegistrarDecisao(atorUsuarioId, agora);
    }

    private void RegistrarDecisao(Guid atorUsuarioId, DateTimeOffset agora)
    {
        DecididoEmUtc = agora.ToUniversalTime();
        DecididoPorUsuarioId = atorUsuarioId;
    }

    private void ExigirPendente(string acao)
    {
        if (Estado != EstadoDaFoto.Pendente)
        {
            throw new InvalidOperationException(
                $"Somente foto pendente pode ser {acao}.");
        }
    }

    private static void ExigirAtor(Guid atorUsuarioId)
    {
        if (atorUsuarioId == Guid.Empty)
        {
            throw new ArgumentException("O responsável é obrigatório.", nameof(atorUsuarioId));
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

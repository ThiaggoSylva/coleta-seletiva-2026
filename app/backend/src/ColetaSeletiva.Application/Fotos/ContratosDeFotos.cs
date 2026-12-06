using ColetaSeletiva.Domain.Fotos;
using FluentResults;

namespace ColetaSeletiva.Application.Fotos;

/// <summary>
/// Configuração de armazenamento e limites de foto (DT-48). A pasta deve ficar fora de
/// <c>wwwroot</c>; nenhum limite tem valor fixo no domínio.
/// </summary>
public sealed record OpcoesDeFotos
{
    public const int QuantidadeMaximaPorPontoPadrao = 6;
    public const long TamanhoMaximoEmBytesPadrao = 5 * 1024 * 1024;
    public const int LarguraMaximaPadrao = 8000;
    public const int AlturaMaximaPadrao = 8000;
    public const int LadoMinimoPadrao = 200;

    public string Pasta { get; init; } = "dados/fotos";

    public int QuantidadeMaximaPorPonto { get; init; } = QuantidadeMaximaPorPontoPadrao;

    public long TamanhoMaximoEmBytes { get; init; } = TamanhoMaximoEmBytesPadrao;

    public int LarguraMaxima { get; init; } = LarguraMaximaPadrao;

    public int AlturaMaxima { get; init; } = AlturaMaximaPadrao;

    public int LadoMinimo { get; init; } = LadoMinimoPadrao;

    public void Validar()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Pasta);

        if (QuantidadeMaximaPorPonto <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Fotos:QuantidadeMaximaPorPonto' deve ser positiva.");
        }

        if (TamanhoMaximoEmBytes <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Fotos:TamanhoMaximoEmBytes' deve ser positiva.");
        }

        if (LarguraMaxima <= 0 || AlturaMaxima <= 0 || LadoMinimo <= 0)
        {
            throw new InvalidOperationException(
                "As dimensões configuradas para fotos devem ser positivas.");
        }

        if (LadoMinimo > LarguraMaxima || LadoMinimo > AlturaMaxima)
        {
            throw new InvalidOperationException(
                "O lado mínimo da foto não pode exceder as dimensões máximas.");
        }
    }
}

public static class LimitesDeFotos
{
    /// <summary>
    /// Teto do corpo multipart, com folga para cabeçalhos do formulário. O limite
    /// efetivo do arquivo continua sendo o configurado em <see cref="OpcoesDeFotos"/>.
    /// </summary>
    public const int TamanhoMaximoDaRequisicaoEmBytes = 10 * 1024 * 1024;

    public const int NomeDoArquivoMaxLength = 255;
}

public sealed record FotoDePontoResposta(
    Guid Id,
    Guid PontoColetaId,
    string Estado,
    string TipoConteudo,
    long TamanhoBytes,
    int Largura,
    int Altura,
    DateTimeOffset CriadoEmUtc,
    DateTimeOffset? DecididoEmUtc,
    string? Motivo);

public sealed record UploadDeFoto(
    Stream Conteudo,
    string NomeDoArquivo,
    string? TipoDeclarado,
    long TamanhoBytes);

public sealed record ConteudoDaFoto(Stream Conteudo, string TipoConteudo);

/// <summary>Imagem já decodificada, reencodada sem metadados e com hash (DT-48).</summary>
public sealed record ImagemNormalizada(
    byte[] Conteudo,
    string TipoConteudo,
    string Extensao,
    int Largura,
    int Altura,
    string Hash);

public interface IValidadorDeImagem
{
    /// <summary>
    /// Valida por assinatura e decodificação real, aplica os limites e reencoda sem
    /// EXIF/GPS. Arquivo que não decodifica retorna <see cref="Erros.ErroDeFormatoNaoSuportado"/>.
    /// </summary>
    Result<ImagemNormalizada> Validar(byte[] conteudo, OpcoesDeFotos opcoes);
}

public interface IArmazenamentoDeFotos
{
    /// <summary>Grava o conteúdo normalizado e devolve o nome opaco gerado pelo servidor.</summary>
    Task<string> SalvarAsync(
        byte[] conteudo,
        string extensao,
        CancellationToken cancellationToken = default);

    Task<Stream?> AbrirAsync(string nomeDoArquivo, CancellationToken cancellationToken = default);

    Task RemoverAsync(string nomeDoArquivo, CancellationToken cancellationToken = default);
}

public interface IFotosDePontos
{
    Task<Result<IReadOnlyList<FotoDePontoResposta>>> ListarAsync(
        Guid organizacaoId,
        Guid pontoId,
        CancellationToken cancellationToken = default);

    Task<Result<FotoDePontoResposta>> EnviarAsync(
        Guid organizacaoId,
        Guid autorUsuarioId,
        Guid pontoId,
        UploadDeFoto arquivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<FotoDePontoResposta>> AprovarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<FotoDePontoResposta>> RejeitarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<FotoDePontoResposta>> RemoverAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<ConteudoDaFoto>> ObterPublicaAsync(
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<FotoDePontoResposta>>> ListarPublicasAsync(
        Guid pontoId,
        CancellationToken cancellationToken = default);
}

public static class ConversaoDeFoto
{
    public static FotoDePontoResposta ParaResposta(FotoDePonto foto)
    {
        ArgumentNullException.ThrowIfNull(foto);

        return new FotoDePontoResposta(
            foto.Id,
            foto.PontoColetaId,
            foto.Estado.ToString(),
            foto.TipoConteudo,
            foto.TamanhoBytes,
            foto.Largura,
            foto.Altura,
            foto.CriadoEmUtc,
            foto.DecididoEmUtc,
            foto.Motivo);
    }
}

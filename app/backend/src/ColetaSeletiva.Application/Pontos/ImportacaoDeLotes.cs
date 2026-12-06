using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Porta de persistência de lotes e candidatos de importação (RF-28, RN-14).
/// </summary>
public interface ILotesImportacao
{
    Task<ResultadoDoLote> ImportarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        FonteImportacao fonte,
        string nomeDoArquivo,
        long tamanhoBytes,
        string hashDoArquivo,
        ResultadoDaImportacao resultadoDaLeitura,
        string? avisos = null,
        CancellationToken cancellationToken = default);
}

/// <summary>Resultado da persistência de um lote.</summary>
public sealed record ResultadoDoLote(
    Guid LoteImportacaoId,
    int TotalLinhas,
    int CandidatosCriados,
    int Duplicados,
    int ComPendenciaDeTipo,
    bool LoteJaExistente);

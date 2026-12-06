using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Domain.Entidades;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Entrada da semeadura de candidatos a partir de uma fonte pública (DT-35, DT-43).
/// </summary>
public sealed record SemearPontosPublicosEntrada(
    int? MunicipioId = null,
    double? Latitude = null,
    double? Longitude = null,
    double? RaioKm = null,
    IReadOnlyList<string>? CodigosDeTipos = null,
    int MaximoDePontos = 100);

/// <summary>
/// Resultado da semeadura de candidatos a partir de fonte pública (DT-43).
/// </summary>
public sealed record SemeaduraDePontosPublicosResultado(
    Guid LoteImportacaoId,
    int TotalLinhas,
    int CandidatosCriados,
    int Duplicados,
    int ComPendenciaDeTipo,
    bool LoteJaExistente,
    string? Aviso);

/// <summary>
/// Porta de semeadura de candidatos (nunca pontos) a partir de fonte pública.
/// Habilitada apenas por configuração; com a flag desligada, a operação é recusada.
/// </summary>
public interface ISemeaduraDePontosPublicos
{
    Task<Result<SemeaduraDePontosPublicosResultado>> SemearAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        SemearPontosPublicosEntrada entrada,
        CancellationToken cancellationToken = default);
}
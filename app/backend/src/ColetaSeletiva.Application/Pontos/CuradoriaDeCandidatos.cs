using ColetaSeletiva.Application.Catalogo;
using ColetaSeletiva.Domain.Entidades;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Entrada de aprovação de um candidato, com possibilidade de correção final
/// dos dados do ponto (RF-28, RN-14).
/// </summary>
public sealed record AprovarCandidatoEntrada(
    string? Nome = null,
    int? MunicipioId = null,
    string? Bairro = null,
    string? Rua = null,
    string? Numero = null,
    string? Complemento = null,
    string? Cep = null,
    double? Latitude = null,
    double? Longitude = null,
    string? Observacoes = null,
    string? Status = null,
    IReadOnlyList<HorarioDoPontoEntrada>? Horarios = null,
    IReadOnlyList<Guid>? TiposResiduoIds = null);

/// <summary>
/// Entrada de correção de um candidato (RF-28, RN-14).
/// </summary>
public sealed record CorrigirCandidatoEntrada(
    string? Nome = null,
    string? Endereco = null,
    double? Latitude = null,
    double? Longitude = null,
    IReadOnlyList<string>? Tipos = null,
    string? HorariosLidos = null,
    int? MunicipioId = null,
    string? Uf = null,
    string? Bairro = null,
    string? Rua = null,
    string? Numero = null,
    string? Cep = null);

/// <summary>
/// Resultado resumido da correção de um candidato.
/// </summary>
public sealed record RejeitarCandidatoEntrada(string? Motivo = null);

public sealed record CandidatoCorrigidoResposta(
    Guid Id,
    string Nome,
    bool PendenciaDeTipo);

/// <summary>
/// Porta de curadoria de candidatos de importação (RF-28, RN-14, DT-43).
/// </summary>
public interface ICuradoriaDeCandidatos
{
    Task<Result<PontoDetalhe>> AprovarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        Guid candidatoId,
        AprovarCandidatoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<CandidatoCorrigidoResposta>> CorrigirAsync(
        Guid organizacaoId,
        Guid candidatoId,
        CorrigirCandidatoEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result> RejeitarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        Guid candidatoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default);
}
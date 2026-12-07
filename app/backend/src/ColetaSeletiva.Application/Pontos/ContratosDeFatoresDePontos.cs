using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

public sealed record FatorDePontosResposta(
    Guid Id,
    Guid TipoResiduoId,
    string TipoCodigo,
    string TipoNome,
    string Unidade,
    decimal Fator,
    DateOnly VigenteDe,
    DateOnly? VigenteAte);

/// <summary>
/// Novo fator de um tipo habilitado. O fator anterior em aberto é encerrado na véspera e
/// nunca editado, preservando os lançamentos já gerados (RF-04; DT-45).
/// </summary>
public sealed record FatorDePontosEntrada(
    Guid TipoResiduoId,
    decimal Fator,
    DateOnly VigenteDe);

public sealed record DefinirFatoresDePontosEntrada(
    IReadOnlyList<FatorDePontosEntrada> Fatores);

public interface IFatoresDePontos
{
    Task<IReadOnlyList<FatorDePontosResposta>> ListarAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<FatorDePontosResposta>>> DefinirAsync(
        Guid organizacaoId,
        IReadOnlyCollection<FatorDePontosEntrada> fatores,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);
}

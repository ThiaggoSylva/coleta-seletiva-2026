using ColetaSeletiva.Application.Retiradas;
using FluentResults;

namespace ColetaSeletiva.Application.Coletor;

/// <summary>Execução registrada no dispositivo enquanto estava sem conexão (RF-15; DT-29).</summary>
public sealed record ExecucaoPendenteEntrada(
    Guid ChaveSincronizacao,
    Guid RotaId,
    string VersaoDaRota,
    Guid SolicitacaoDeRetiradaId,
    IReadOnlyList<ItemExecutadoEntrada> Quantidades,
    DateTimeOffset InstanteLocal);

/// <summary>Lote de execuções enviado pelo coletor ao reconectar (RF-16).</summary>
public sealed record SincronizacaoDeExecucoesEntrada(
    IReadOnlyList<ExecucaoPendenteEntrada> Execucoes);

/// <summary>Resultado por item: aplicado, conflito ou erro com motivo (RN-08; DT-29).</summary>
public sealed record ResultadoDaExecucaoResposta(
    Guid ChaveSincronizacao,
    string Situacao,
    string? Motivo);

public sealed record SincronizacaoDeExecucoesResposta(
    IReadOnlyList<ResultadoDaExecucaoResposta> Resultados);

public static class SituacoesDaSincronizacao
{
    public const string Aplicado = "aplicado";
    public const string Conflito = "conflito";
    public const string Erro = "erro";
}

public interface ISincronizacaoDeExecucoes
{
    Task<Result<SincronizacaoDeExecucoesResposta>> SincronizarAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        SincronizacaoDeExecucoesEntrada entrada,
        CancellationToken cancellationToken = default);
}

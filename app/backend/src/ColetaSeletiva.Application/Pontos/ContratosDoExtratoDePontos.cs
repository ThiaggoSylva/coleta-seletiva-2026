namespace ColetaSeletiva.Application.Pontos;

/// <summary>Tipo de resíduo de origem do lançamento, sem dado pessoal (RF-07; RNF-04).</summary>
public sealed record TipoDoResiduoDoExtrato(
    Guid Id,
    string Codigo,
    string Nome,
    string Unidade);

/// <summary>Linha do extrato do cidadão (RF-07; RN-02; DT-46).</summary>
public sealed record LancamentoDoExtratoResposta(
    Guid Id,
    string Tipo,
    int Pontos,
    decimal Fator,
    DateTimeOffset OcorridoEmUtc,
    string? Motivo,
    Guid OrganizacaoId,
    Guid RegistroVolumeId,
    decimal? Quantidade,
    TipoDoResiduoDoExtrato? TipoResiduo);

public sealed record FaixaDeNivelDoCidadao(string Nome, int PontosMinimos);

public sealed record NivelDoCidadaoResposta(string Nome, int PontosMinimos);

/// <summary>
/// Extrato paginado do próprio cidadão com saldo, acumulado e nível (RF-07; RN-04; DT-46).
/// O saldo e o acumulado são derivados dos lançamentos; pendências não entram em nenhum dos dois.
/// </summary>
public sealed record ExtratoDePontosResposta(
    IReadOnlyList<LancamentoDoExtratoResposta> Itens,
    int Pagina,
    int TamanhoPagina,
    int Total,
    long Saldo,
    long PontosAcumulados,
    NivelDoCidadaoResposta? Nivel,
    FaixaDeNivelDoCidadao? ProximoNivel,
    int? PontosParaProximoNivel);

public interface IExtratoDePontos
{
    Task<ExtratoDePontosResposta> ObterAsync(
        Guid cidadaoId,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lançamento do próprio cidadão. Um identificador de outro cidadão não é encontrado
    /// e responde 404, sem revelar a existência do lançamento (RF-07; RNF-04).
    /// </summary>
    Task<LancamentoDoExtratoResposta?> ObterLancamentoAsync(
        Guid cidadaoId,
        Guid lancamentoId,
        CancellationToken cancellationToken = default);
}

using ColetaSeletiva.Application.Coletor;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Coletor;

/// <summary>
/// Aplica as execuções offline do coletor uma única vez por chave, reusando a
/// regra de execução da v1 e preservando conflitos sem gravar volume
/// (RF-16; RN-07; RN-08; DT-29).
/// </summary>
internal sealed class SincronizacaoDeExecucoes : ISincronizacaoDeExecucoes
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly IRetiradas _retiradas;
    private readonly TimeProvider _relogio;

    public SincronizacaoDeExecucoes(
        ColetaSeletivaDbContext dbContext,
        IRetiradas retiradas,
        TimeProvider relogio)
    {
        _dbContext = dbContext;
        _retiradas = retiradas;
        _relogio = relogio;
    }

    public async Task<Result<SincronizacaoDeExecucoesResposta>> SincronizarAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        SincronizacaoDeExecucoesEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        var resultados = new List<ResultadoDaExecucaoResposta>(entrada.Execucoes.Count);

        foreach (var execucao in entrada.Execucoes)
        {
            resultados.Add(
                await AplicarExecucaoAsync(
                    organizacaoId,
                    coletorUsuarioId,
                    execucao,
                    cancellationToken));
        }

        return Result.Ok(new SincronizacaoDeExecucoesResposta(resultados));
    }

    private async Task<ResultadoDaExecucaoResposta> AplicarExecucaoAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        ExecucaoPendenteEntrada execucao,
        CancellationToken cancellationToken)
    {
        var jaAplicada = await _dbContext.ChavesDeSincronizacao
            .AsNoTracking()
            .AnyAsync(
                chave => chave.OrganizacaoId == organizacaoId
                    && chave.Chave == execucao.ChaveSincronizacao,
                cancellationToken);

        if (jaAplicada)
        {
            return Aplicado(execucao);
        }

        var rota = await _dbContext.Rotas
            .AsNoTracking()
            .Include(item => item.Itens)
            .FirstOrDefaultAsync(
                candidata => candidata.Id == execucao.RotaId
                    && candidata.ColetorUsuarioId == coletorUsuarioId
                    && (candidata.Estado == EstadoDaRota.Planejada
                        || candidata.Estado == EstadoDaRota.EmAndamento),
                cancellationToken);

        if (rota is null)
        {
            return Conflito(execucao, "A rota não está mais ativa para você.");
        }

        var pertenceARota = rota.Itens.Any(
            item => item.SolicitacaoDeRetiradaId == execucao.SolicitacaoDeRetiradaId && item.Ativa);

        if (!pertenceARota)
        {
            return Conflito(execucao, "A retirada não pertence à sua rota ativa.");
        }

        var solicitacao = await _dbContext.SolicitacoesDeRetirada
            .AsNoTracking()
            .FirstOrDefaultAsync(
                candidata => candidata.Id == execucao.SolicitacaoDeRetiradaId
                    && candidata.OrganizacaoId == organizacaoId,
                cancellationToken);

        if (solicitacao is null)
        {
            return Conflito(execucao, "A retirada não pertence à sua rota ativa.");
        }

        var motivo = MotivoDoConflito(solicitacao, rota);
        if (motivo is not null)
        {
            return Conflito(execucao, motivo);
        }

        await using var transacao = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var execucaoAplicada = await _retiradas.ExecutarAsync(
            organizacaoId,
            coletorUsuarioId,
            execucao.SolicitacaoDeRetiradaId,
            new ExecutarRetiradaEntrada(execucao.Quantidades),
            cancellationToken);

        if (execucaoAplicada.IsFailed)
        {
            return Erro(execucao, string.Join(" ", execucaoAplicada.Errors.Select(erro => erro.Message)));
        }

        _dbContext.ChavesDeSincronizacao.Add(
            ChaveDeSincronizacao.Criar(
                organizacaoId,
                execucao.ChaveSincronizacao,
                execucao.SolicitacaoDeRetiradaId,
                execucao.RotaId,
                coletorUsuarioId,
                _relogio.GetUtcNow()));

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);

        return Aplicado(execucao);
    }

    private static string? MotivoDoConflito(SolicitacaoDeRetirada solicitacao, Rota rota)
    {
        return solicitacao.Estado switch
        {
            EstadoSolicitacao.Agendada => solicitacao.DataLocal != rota.DataLocal
                || solicitacao.Periodo != rota.Periodo
                    ? "A retirada foi reagendada para outra data ou período."
                    : null,
            EstadoSolicitacao.Cancelada => "A retirada foi cancelada.",
            EstadoSolicitacao.Recusada => "A retirada foi recusada pela organização.",
            EstadoSolicitacao.Coletada => "A retirada já foi registrada como coletada.",
            EstadoSolicitacao.NaoRealizada => "A retirada foi marcada como não realizada.",
            _ => "A retirada não está pronta para execução.",
        };
    }

    private static ResultadoDaExecucaoResposta Aplicado(ExecucaoPendenteEntrada execucao) =>
        new(execucao.ChaveSincronizacao, SituacoesDaSincronizacao.Aplicado, null);

    private static ResultadoDaExecucaoResposta Conflito(
        ExecucaoPendenteEntrada execucao,
        string motivo) =>
        new(execucao.ChaveSincronizacao, SituacoesDaSincronizacao.Conflito, motivo);

    private static ResultadoDaExecucaoResposta Erro(
        ExecucaoPendenteEntrada execucao,
        string motivo) =>
        new(execucao.ChaveSincronizacao, SituacoesDaSincronizacao.Erro, motivo);
}

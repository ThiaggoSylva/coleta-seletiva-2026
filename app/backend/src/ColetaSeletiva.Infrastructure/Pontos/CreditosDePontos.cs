using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class CreditosDePontos : ICreditosDePontos
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public CreditosDePontos(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AdicionarCreditoDoVolumeAsync(
        RegistroDeVolume volume,
        Guid? cidadaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(volume);

        // Sem cidadão identificado não há pontos (RN-03); ajustes corrigem, não creditam.
        if (cidadaoId is not Guid cidadao || cidadao == Guid.Empty)
        {
            return;
        }

        if (volume.Origem == OrigemDoVolume.Ajuste || volume.Quantidade <= 0)
        {
            return;
        }

        var fator = await _dbContext
            .FatoresDePontos
            .AsNoTracking()
            .Where(item => item.OrganizacaoId == volume.OrganizacaoId
                && item.TipoResiduoId == volume.TipoResiduoId
                && item.VigenteDe <= volume.DataLocal
                && (item.VigenteAte == null || item.VigenteAte >= volume.DataLocal))
            .OrderByDescending(item => item.VigenteDe)
            .FirstOrDefaultAsync(cancellationToken);

        // Tipo sem fator vigente não gera pontos e não impede o registro (RF-04).
        if (fator is null)
        {
            return;
        }

        _dbContext.LancamentosDePontos.Add(
            LancamentoDePontos.CriarCredito(
                cidadao,
                volume.OrganizacaoId,
                volume.Id,
                volume.Quantidade,
                fator.Fator,
                volume.OcorridoEmUtc));
    }

    public async Task AdicionarCorrecaoDoAjusteAsync(
        RegistroDeVolume original,
        RegistroDeVolume ajuste,
        decimal totalAposAjuste,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(ajuste);

        var lancamentos = await _dbContext
            .LancamentosDePontos
            .Where(lancamento => lancamento.RegistroVolumeId == original.Id)
            .OrderBy(lancamento => lancamento.OcorridoEmUtc)
            .ThenBy(lancamento => lancamento.Id)
            .ToListAsync(cancellationToken);

        var credito = lancamentos.FirstOrDefault(
            lancamento => lancamento.Tipo == TipoLancamentoDePontos.Credito);

        // Registro sem cidadão creditado não tem o que corrigir (RN-03).
        if (credito is null)
        {
            return;
        }

        var pontosRecalculados = CalculoDePontos.Calcular(totalAposAjuste, credito.Fator);
        var pontosJaCreditados = lancamentos
            .Where(lancamento => lancamento.Tipo != TipoLancamentoDePontos.Pendencia)
            .Sum(lancamento => lancamento.Pontos);

        var saldo = pontosRecalculados - pontosJaCreditados < 0
            ? await ObterSaldoComLockAsync(credito.CidadaoId, cancellationToken)
            : 0;

        var correcao = CalculoDePontos.CalcularCorrecao(
            pontosRecalculados,
            pontosJaCreditados,
            saldo);

        var motivo = ajuste.Motivo ?? "Ajuste de volume";

        if (correcao.PontosDaCorrecao != 0)
        {
            _dbContext.LancamentosDePontos.Add(
                LancamentoDePontos.CriarCorrecao(
                    credito.CidadaoId,
                    original.OrganizacaoId,
                    original.Id,
                    correcao.PontosDaCorrecao,
                    credito.Fator,
                    ajuste.OcorridoEmUtc,
                    motivo));
        }

        if (correcao.PontosDaPendencia > 0)
        {
            _dbContext.LancamentosDePontos.Add(
                LancamentoDePontos.CriarPendencia(
                    credito.CidadaoId,
                    original.OrganizacaoId,
                    original.Id,
                    correcao.PontosDaPendencia,
                    credito.Fator,
                    ajuste.OcorridoEmUtc,
                    motivo));
        }
    }

    private async Task<long> ObterSaldoComLockAsync(
        Guid cidadaoId,
        CancellationToken cancellationToken)
    {
        // Range lock na carteira do cidadão: duas correções concorrentes não podem
        // levar o saldo abaixo de zero (RN-02; CA-03).
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT [Id] FROM [LancamentoPontos] WITH (UPDLOCK, HOLDLOCK) WHERE [CidadaoId] = {cidadaoId}",
            cancellationToken);

        var saldo = await _dbContext
            .LancamentosDePontos
            .IgnoreQueryFilters()
            .Where(lancamento => lancamento.CidadaoId == cidadaoId
                && lancamento.Tipo != TipoLancamentoDePontos.Pendencia)
            .SumAsync(lancamento => (long?)lancamento.Pontos, cancellationToken) ?? 0L;

        return Math.Max(saldo, 0L);
    }
}

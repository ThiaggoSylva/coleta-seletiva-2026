using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class CreditosDePontos : ICreditosDePontos
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly TimeProvider _relogio;

    public CreditosDePontos(ColetaSeletivaDbContext dbContext, TimeProvider relogio)
    {
        _dbContext = dbContext;
        _relogio = relogio;
    }

    public async Task AdicionarCreditoDoVolumeAsync(
        RegistroDeVolume volume,
        Guid? cidadaoId,
        Guid atorUsuarioId,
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

        var creditoDePontos = LancamentoDePontos.CriarCredito(
            cidadao,
            volume.OrganizacaoId,
            volume.Id,
            volume.Quantidade,
            fator.Fator,
            volume.OcorridoEmUtc);

        _dbContext.LancamentosDePontos.Add(creditoDePontos);
        RegistrarAuditoria(
            creditoDePontos,
            AcoesAuditadas.CreditoDePontosRegistrado,
            atorUsuarioId);
    }

    public async Task AdicionarCorrecaoDoAjusteAsync(
        RegistroDeVolume original,
        RegistroDeVolume ajuste,
        decimal totalAposAjuste,
        Guid atorUsuarioId,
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
            var lancamentoDeCorrecao = LancamentoDePontos.CriarCorrecao(
                credito.CidadaoId,
                original.OrganizacaoId,
                original.Id,
                correcao.PontosDaCorrecao,
                credito.Fator,
                ajuste.OcorridoEmUtc,
                motivo);

            _dbContext.LancamentosDePontos.Add(lancamentoDeCorrecao);
            RegistrarAuditoria(
                lancamentoDeCorrecao,
                AcoesAuditadas.CorrecaoDePontosRegistrada,
                atorUsuarioId);
        }

        if (correcao.PontosDaPendencia > 0)
        {
            var lancamentoDePendencia = LancamentoDePontos.CriarPendencia(
                credito.CidadaoId,
                original.OrganizacaoId,
                original.Id,
                correcao.PontosDaPendencia,
                credito.Fator,
                ajuste.OcorridoEmUtc,
                motivo);

            _dbContext.LancamentosDePontos.Add(lancamentoDePendencia);
            RegistrarAuditoria(
                lancamentoDePendencia,
                AcoesAuditadas.PendenciaDePontosRegistrada,
                atorUsuarioId);
        }
    }

    /// <summary>
    /// Auditoria na mesma transação do lançamento e sem dado pessoal (RN-02; RNF-05).
    /// O identificador do cidadão fica apenas no lançamento, com FK; o evento guarda
    /// somente tipo e pontos, o suficiente para rastrear o crédito e a correção.
    /// </summary>
    private void RegistrarAuditoria(
        LancamentoDePontos lancamento,
        string acao,
        Guid atorUsuarioId)
    {
        _dbContext.Auditorias.Add(new Auditoria
        {
            OrganizacaoId = lancamento.OrganizacaoId,
            AtorUsuarioId = atorUsuarioId,
            Acao = acao,
            Entidade = EntidadesAuditadas.LancamentoPontos,
            EntidadeId = lancamento.Id,
            CorrelacaoId = Guid.NewGuid(),
            OcorridoEmUtc = _relogio.GetUtcNow(),
            CamposAlterados = $"tipo={lancamento.Tipo};pontos={lancamento.Pontos}",
        });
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

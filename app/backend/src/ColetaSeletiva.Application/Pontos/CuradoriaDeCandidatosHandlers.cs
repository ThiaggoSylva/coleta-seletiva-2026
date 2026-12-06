using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

public sealed class AprovarCandidatoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICuradoriaDeCandidatos _curadoria;

    public AprovarCandidatoHandler(ITenantContext tenantContext, ICuradoriaDeCandidatos curadoria)
    {
        _tenantContext = tenantContext;
        _curadoria = curadoria;
    }

    public async Task<Result<PontoDetalhe>> ExecutarAsync(
        Guid candidatoId,
        AprovarCandidatoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<PontoDetalhe>(escopo.Errors);
        }

        return await _curadoria.AprovarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            candidatoId,
            entrada,
            correlacaoId,
            cancellationToken);
    }
}

public sealed class CorrigirCandidatoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICuradoriaDeCandidatos _curadoria;

    public CorrigirCandidatoHandler(ITenantContext tenantContext, ICuradoriaDeCandidatos curadoria)
    {
        _tenantContext = tenantContext;
        _curadoria = curadoria;
    }

    public async Task<Result<CandidatoCorrigidoResposta>> ExecutarAsync(
        Guid candidatoId,
        CorrigirCandidatoEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<CandidatoCorrigidoResposta>(escopo.Errors);
        }

        return await _curadoria.CorrigirAsync(
            escopo.Value.OrganizacaoId,
            candidatoId,
            entrada,
            cancellationToken);
    }
}

public sealed class RejeitarCandidatoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICuradoriaDeCandidatos _curadoria;

    public RejeitarCandidatoHandler(ITenantContext tenantContext, ICuradoriaDeCandidatos curadoria)
    {
        _tenantContext = tenantContext;
        _curadoria = curadoria;
    }

    public async Task<Result> ExecutarAsync(
        Guid candidatoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail(escopo.Errors);
        }

        return await _curadoria.RejeitarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            candidatoId,
            motivo,
            correlacaoId,
            cancellationToken);
    }
}
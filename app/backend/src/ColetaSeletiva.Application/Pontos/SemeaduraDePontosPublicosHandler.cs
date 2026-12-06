using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

public sealed class SemearPontosPublicosHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ISemeaduraDePontosPublicos _semeadura;

    public SemearPontosPublicosHandler(
        ITenantContext tenantContext,
        ISemeaduraDePontosPublicos semeadura)
    {
        _tenantContext = tenantContext;
        _semeadura = semeadura;
    }

    public async Task<Result<SemeaduraDePontosPublicosResultado>> ExecutarAsync(
        SemearPontosPublicosEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<SemeaduraDePontosPublicosResultado>(escopo.Errors);
        }

        return await _semeadura.SemearAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            entrada,
            cancellationToken);
    }
}
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Rotas;

/// <summary>
/// Casos de uso da rota: montagem, reordenação, atribuição de coletor e
/// transições de estado (RF-12; RF-13; RN-05; RN-06; DT-28).
/// </summary>
public sealed class MontarRotaHandler : ManipuladorDaOrganizacao
{
    private readonly IRotas _rotas;

    public MontarRotaHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IRotas rotas)
        : base(tenantContext, auditoria, unidadeDeTrabalho, relogio)
    {
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        MontarRotaEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        return ExecutarComAuditoriaAsync(
            correlacaoId,
            AcoesAuditadas.RotaMontada,
            EntidadesAuditadas.Rota,
            rota => rota.Id,
            escopo => _rotas.MontarAsync(
                escopo.OrganizacaoId,
                escopo.AtorUsuarioId,
                entrada,
                cancellationToken),
            cancellationToken);
    }
}

public sealed class ReordenarRotaHandler : ManipuladorDaOrganizacao
{
    private readonly IRotas _rotas;

    public ReordenarRotaHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IRotas rotas)
        : base(tenantContext, auditoria, unidadeDeTrabalho, relogio)
    {
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        Guid rotaId,
        ReordenarRotaEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (rotaId == Guid.Empty)
        {
            return Task.FromResult(
                Result.Fail<RotaResposta>(
                    new ErroDeValidacao("id", "Informe a rota.")));
        }

        return ExecutarComAuditoriaAsync(
            correlacaoId,
            AcoesAuditadas.RotaReordenada,
            EntidadesAuditadas.Rota,
            rota => rota.Id,
            escopo => _rotas.ReordenarAsync(
                escopo.OrganizacaoId,
                rotaId,
                entrada,
                cancellationToken),
            cancellationToken);
    }
}

public sealed class AtribuirColetorDaRotaHandler : ManipuladorDaOrganizacao
{
    private readonly IRotas _rotas;

    public AtribuirColetorDaRotaHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IRotas rotas)
        : base(tenantContext, auditoria, unidadeDeTrabalho, relogio)
    {
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        Guid rotaId,
        AtribuirColetorEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (rotaId == Guid.Empty)
        {
            return Task.FromResult(
                Result.Fail<RotaResposta>(
                    new ErroDeValidacao("id", "Informe a rota.")));
        }

        return ExecutarComAuditoriaAsync(
            correlacaoId,
            AcoesAuditadas.RotaColetorAtribuido,
            EntidadesAuditadas.Rota,
            rota => rota.Id,
            escopo => _rotas.AtribuirColetorAsync(
                escopo.OrganizacaoId,
                rotaId,
                entrada,
                cancellationToken),
            cancellationToken);
    }
}

public sealed class TransicionarRotaHandler : ManipuladorDaOrganizacao
{
    private readonly IRotas _rotas;

    public TransicionarRotaHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IRotas rotas)
        : base(tenantContext, auditoria, unidadeDeTrabalho, relogio)
    {
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        Guid rotaId,
        string acao,
        TransicionarRotaEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (rotaId == Guid.Empty)
        {
            return Task.FromResult(
                Result.Fail<RotaResposta>(
                    new ErroDeValidacao("id", "Informe a rota.")));
        }

        return ExecutarComAuditoriaAsync(
            correlacaoId,
            AcaoDaTransicao(acao),
            EntidadesAuditadas.Rota,
            rota => rota.Id,
            escopo => _rotas.TransicionarAsync(
                escopo.OrganizacaoId,
                rotaId,
                acao,
                entrada,
                cancellationToken),
            cancellationToken);
    }

    private static string AcaoDaTransicao(string acao) => acao?.ToLowerInvariant() switch
    {
        "iniciar" => AcoesAuditadas.RotaIniciada,
        "concluir" => AcoesAuditadas.RotaConcluida,
        "cancelar" => AcoesAuditadas.RotaCancelada,
        _ => AcoesAuditadas.RotaEstadoRecusado,
    };
}

public sealed class ListarRotasHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRotas _rotas;

    public ListarRotasHandler(ITenantContext tenantContext, IRotas rotas)
    {
        _tenantContext = tenantContext;
        _rotas = rotas;
    }

    public async Task<Result<IReadOnlyList<RotaResposta>>> ExecutarAsync(
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default)
    {
        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao
            .EscopoDaOrganizacaoHelper.Obter(_tenantContext);

        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<RotaResposta>>(escopo.Errors);
        }

        return Result.Ok(
            await _rotas.ListarAsync(
                escopo.Value.OrganizacaoId,
                filtro,
                cancellationToken));
    }
}

public sealed class ObterRotaHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRotas _rotas;

    public ObterRotaHandler(ITenantContext tenantContext, IRotas rotas)
    {
        _tenantContext = tenantContext;
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        Guid rotaId,
        CancellationToken cancellationToken = default)
    {
        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao
            .EscopoDaOrganizacaoHelper.Obter(_tenantContext);

        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail<RotaResposta>(escopo.Errors));
        }

        return _rotas.ObterAsync(
            escopo.Value.OrganizacaoId,
            rotaId,
            cancellationToken);
    }
}

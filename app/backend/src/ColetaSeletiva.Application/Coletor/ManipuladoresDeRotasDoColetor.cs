using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Rotas;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Coletor;

/// <summary>
/// Rota visível ao coletor: apenas as atribuídas a ele na própria organização
/// (RF-14; RNF-06; CA-10).
/// </summary>
public sealed class ListarRotasDoColetorHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRotas _rotas;

    public ListarRotasDoColetorHandler(ITenantContext tenantContext, IRotas rotas)
    {
        _tenantContext = tenantContext;
        _rotas = rotas;
    }

    public async Task<Result<IReadOnlyList<RotaResposta>>> ExecutarAsync(
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default)
    {
        var escopo = ObterEscopo(_tenantContext);

        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<RotaResposta>>(escopo.Errors);
        }

        return Result.Ok(
            await _rotas.ListarDoColetorAsync(
                escopo.Value.OrganizacaoId,
                escopo.Value.UsuarioId,
                filtro,
                cancellationToken));
    }

    internal static Result<(Guid OrganizacaoId, Guid UsuarioId)> ObterEscopo(
        ITenantContext tenantContext)
    {
        if (!tenantContext.Autenticado)
        {
            return Result.Fail<(Guid, Guid)>(
                new ErroNaoAutenticado(
                    "É necessário autenticar para consultar a rota do coletor."));
        }

        return tenantContext.OrganizacaoId is Guid organizacaoId
            && tenantContext.UsuarioId is Guid usuarioId
            ? Result.Ok((organizacaoId, usuarioId))
            : Result.Fail<(Guid, Guid)>(
                new ErroDeAcessoNegado(
                    "A consulta de rota é exclusiva do coletor da organização."));
    }
}

/// <summary>
/// Download da rota do coletor. Rota de outro coletor ou de outra organização
/// responde 404 sem devolver dados (RNF-06; CA-10).
/// </summary>
public sealed class ObterRotaDoColetorHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRotas _rotas;

    public ObterRotaDoColetorHandler(ITenantContext tenantContext, IRotas rotas)
    {
        _tenantContext = tenantContext;
        _rotas = rotas;
    }

    public Task<Result<RotaResposta>> ExecutarAsync(
        Guid rotaId,
        CancellationToken cancellationToken = default)
    {
        if (rotaId == Guid.Empty)
        {
            return Task.FromResult(
                Result.Fail<RotaResposta>(
                    new ErroNaoEncontrado("Rota não encontrada.")));
        }

        var escopo = ListarRotasDoColetorHandler.ObterEscopo(_tenantContext);

        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail<RotaResposta>(escopo.Errors));
        }

        return _rotas.ObterDoColetorAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.UsuarioId,
            rotaId,
            cancellationToken);
    }
}

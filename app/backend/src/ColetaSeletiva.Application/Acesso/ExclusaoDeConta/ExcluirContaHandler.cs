using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Acesso.ExclusaoDeConta;

public interface IExclusaoDeConta
{
    Task<Result> ExcluirAsync(Guid cidadaoId, CancellationToken cancellationToken = default);
}

public sealed class ExcluirContaHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IExclusaoDeConta _exclusao;

    public ExcluirContaHandler(
        ITenantContext tenantContext,
        IExclusaoDeConta exclusao)
    {
        _tenantContext = tenantContext;
        _exclusao = exclusao;
    }

    public async Task<Result> ExecutarAsync(CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.Autenticado)
        {
            return Result.Fail(new ErroNaoAutenticado("É necessário autenticar para excluir a conta."));
        }

        if (!_tenantContext.EhCidadao
            || !_tenantContext.EscopoValido
            || _tenantContext.UsuarioId is not Guid cidadaoId)
        {
            return Result.Fail(new ErroDeAcessoNegado("A exclusão de conta é exclusiva do cidadão."));
        }

        return await _exclusao.ExcluirAsync(cidadaoId, cancellationToken);
    }
}

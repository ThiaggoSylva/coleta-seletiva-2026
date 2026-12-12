using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Impacto;

/// <summary>Leitura do estado de publicação da estimativa da própria organização.</summary>
public sealed class ObterImpactoPublicoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IPublicacaoDeImpacto _publicacao;

    public ObterImpactoPublicoHandler(
        ITenantContext tenantContext,
        IPublicacaoDeImpacto publicacao)
    {
        _tenantContext = tenantContext;
        _publicacao = publicacao;
    }

    public async Task<Result<ImpactoPublicoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_tenantContext.Autenticado
            || _tenantContext.EhCidadao
            || !_tenantContext.EscopoValido
            || _tenantContext.OrganizacaoId is not Guid organizacaoId)
        {
            return Result.Fail<ImpactoPublicoResposta>(
                new ErroDeAcessoNegado("A leitura é exclusiva da organização."));
        }

        var resposta = await _publicacao.ObterAsync(organizacaoId, cancellationToken);

        return resposta is null
            ? Result.Fail<ImpactoPublicoResposta>(
                new ErroNaoEncontrado("Organização não encontrada."))
            : Result.Ok(resposta);
    }
}

using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Coletor;

/// <summary>
/// Recebe o lote de execuções offline do coletor e devolve o resultado por item
/// (RF-16; RN-07; RN-08; DT-29).
/// </summary>
public sealed class SincronizarExecucoesHandler
{
    /// <summary>Limite conservador por lote, revisado com o primeiro uso real.</summary>
    public const int TamanhoMaximoDoLote = 100;

    private readonly ITenantContext _tenantContext;
    private readonly ISincronizacaoDeExecucoes _sincronizacao;

    public SincronizarExecucoesHandler(
        ITenantContext tenantContext,
        ISincronizacaoDeExecucoes sincronizacao)
    {
        _tenantContext = tenantContext;
        _sincronizacao = sincronizacao;
    }

    public async Task<Result<SincronizacaoDeExecucoesResposta>> ExecutarAsync(
        SincronizacaoDeExecucoesEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        if (entrada.Execucoes.Count == 0)
        {
            return Result.Fail<SincronizacaoDeExecucoesResposta>(
                new ErroDeValidacao("execucoes", "Informe ao menos uma execução."));
        }

        if (entrada.Execucoes.Count > TamanhoMaximoDoLote)
        {
            return Result.Fail<SincronizacaoDeExecucoesResposta>(
                new ErroDeValidacao(
                    "execucoes",
                    $"Envie no máximo {TamanhoMaximoDoLote} execuções por lote."));
        }

        if (entrada.Execucoes.Any(execucao => execucao.ChaveSincronizacao == Guid.Empty))
        {
            return Result.Fail<SincronizacaoDeExecucoesResposta>(
                new ErroDeValidacao(
                    "execucoes",
                    "Toda execução precisa da chave de sincronização."));
        }

        if (!_tenantContext.Autenticado)
        {
            return Result.Fail<SincronizacaoDeExecucoesResposta>(
                new ErroNaoAutenticado(
                    "É necessário autenticar para sincronizar as execuções."));
        }

        // O coletor também usa este endpoint, então o escopo exige organização e
        // usuário, mas não a exclusividade do administrador.
        if (_tenantContext.OrganizacaoId is not Guid organizacaoId
            || _tenantContext.UsuarioId is not Guid atorUsuarioId)
        {
            return Result.Fail<SincronizacaoDeExecucoesResposta>(
                new ErroDeAcessoNegado(
                    "A sincronização é exclusiva do coletor da organização."));
        }

        return await _sincronizacao.SincronizarAsync(
            organizacaoId,
            atorUsuarioId,
            entrada,
            cancellationToken);
    }
}

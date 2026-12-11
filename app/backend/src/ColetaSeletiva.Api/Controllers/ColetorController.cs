using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Coletor;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>
/// Sincronização das execuções registradas offline pelo coletor (RF-16; DT-29).
/// </summary>
[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteColetor)]
[Route("api/v1/coletor")]
public sealed class ColetorController : ControllerBase
{
    private readonly SincronizarExecucoesHandler _sincronizarExecucoes;

    public ColetorController(SincronizarExecucoesHandler sincronizarExecucoes)
    {
        _sincronizarExecucoes = sincronizarExecucoes;
    }

    /// <summary>
    /// Processa cada execução do lote uma única vez por chave. Devolve 200 quando
    /// tudo foi aplicado e 207 quando algum item ficou em conflito ou com erro.
    /// </summary>
    [HttpPost("sincronizacoes")]
    [ProducesResponseType<SincronizacaoDeExecucoesResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<SincronizacaoDeExecucoesResposta>(StatusCodes.Status207MultiStatus)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Sincronizar(
        SincronizacaoDeExecucoesEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _sincronizarExecucoes.ExecutarAsync(entrada, cancellationToken);

        if (resultado.IsFailed)
        {
            return this.ParaProblemDetails(resultado.Errors);
        }

        var resposta = resultado.Value;
        var tudoAplicado = resposta.Resultados.All(
            item => item.Situacao == SituacoesDaSincronizacao.Aplicado);

        return tudoAplicado
            ? Ok(resposta)
            : StatusCode(StatusCodes.Status207MultiStatus, resposta);
    }
}

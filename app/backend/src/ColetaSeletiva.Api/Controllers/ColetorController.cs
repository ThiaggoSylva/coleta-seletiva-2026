using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Coletor;
using ColetaSeletiva.Application.Rotas;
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
    private readonly ListarRotasDoColetorHandler _listarRotas;
    private readonly ObterRotaDoColetorHandler _obterRota;

    public ColetorController(
        SincronizarExecucoesHandler sincronizarExecucoes,
        ListarRotasDoColetorHandler listarRotas,
        ObterRotaDoColetorHandler obterRota)
    {
        _sincronizarExecucoes = sincronizarExecucoes;
        _listarRotas = listarRotas;
        _obterRota = obterRota;
    }

    /// <summary>
    /// Lista apenas as rotas atribuídas ao coletor autenticado na própria
    /// organização, com filtro opcional por data e período (RF-14; RNF-06).
    /// </summary>
    [HttpGet("rotas")]
    [ProducesResponseType<IReadOnlyList<RotaResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ListarRotas(
        [FromQuery] DateOnly? data,
        [FromQuery] string? periodo,
        CancellationToken cancellationToken)
    {
        var resultado = await _listarRotas.ExecutarAsync(
            new FiltroDeRotas(data, periodo),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>
    /// Baixa a rota atribuída ao coletor. Rota de outro coletor ou de outra
    /// organização responde 404 sem devolver dados (RNF-06; CA-10).
    /// </summary>
    [HttpGet("rotas/{id:guid}")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ObterRotaDoColetor(
        Guid id,
        CancellationToken cancellationToken)
    {
        var resultado = await _obterRota.ExecutarAsync(id, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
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

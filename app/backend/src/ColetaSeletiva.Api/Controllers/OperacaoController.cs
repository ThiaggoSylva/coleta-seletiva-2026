using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Pontos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>Operações da equipe da organização no atendimento ao cidadão (RF-06; DT-47).</summary>
[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteEquipeDaOrganizacao)]
[Route("api/v1/operacao")]
public sealed class OperacaoController : ControllerBase
{
    private readonly IdentificarCodigoDoCidadaoHandler _identificar;

    public OperacaoController(IdentificarCodigoDoCidadaoHandler identificar)
    {
        _identificar = identificar;
    }

    /// <summary>
    /// Identifica o cidadão pelo código antes do recebimento em ponto, com limite de taxa
    /// e resposta mínima sem dado pessoal (RF-06; DT-47).
    /// </summary>
    [HttpPost("codigos/{codigo}/identificar")]
    [EnableRateLimiting(PoliticasDeLimiteDeTaxa.Identificacao)]
    [ProducesResponseType<CodigoIdentificadoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> IdentificarCodigo(
        string codigo,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _identificar.ExecutarAsync(codigo, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

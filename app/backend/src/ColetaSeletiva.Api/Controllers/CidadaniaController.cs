using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Pontos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>Código pessoal do cidadão (RF-06; DT-47).</summary>
[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
[Route("api/v1/cidadania")]
public sealed class CidadaniaController : ControllerBase
{
    private readonly ObterCodigoDoCidadaoHandler _obterCodigo;
    private readonly RegenerarCodigoDoCidadaoHandler _regenerar;

    public CidadaniaController(
        ObterCodigoDoCidadaoHandler obterCodigo,
        RegenerarCodigoDoCidadaoHandler regenerar)
    {
        _obterCodigo = obterCodigo;
        _regenerar = regenerar;
    }

    /// <summary>Código ativo do próprio cidadão, com a data de geração (RF-06).</summary>
    [HttpGet("codigo")]
    [ProducesResponseType<CodigoDoCidadaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterCodigo(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _obterCodigo.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Regenera o código, invalidando o anterior na mesma transação (RF-06).</summary>
    [HttpPost("codigo/regenerar")]
    [ProducesResponseType<CodigoDoCidadaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegenerarCodigo(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _regenerar.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

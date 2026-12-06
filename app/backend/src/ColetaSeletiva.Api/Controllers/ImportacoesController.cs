using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Pontos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pontos/importacoes")]
public sealed class ImportacoesController : ControllerBase
{
    private readonly SemearPontosPublicosHandler _semear;

    public ImportacoesController(SemearPontosPublicosHandler semear)
    {
        _semear = semear;
    }

    [HttpPost("fonte-publica")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<SemeaduraDePontosPublicosResultado>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SemearFontePublica(
        SemearPontosPublicosEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _semear.ExecutarAsync(entrada, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}
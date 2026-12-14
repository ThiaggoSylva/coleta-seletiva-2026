using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Application.Acesso.ExclusaoDeConta;
using ColetaSeletiva.Application.Acesso.PerfilDoCidadao;
using ColetaSeletiva.Application.Acesso.SegundoFator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/conta")]
public sealed class ContaController : ControllerBase
{
    private readonly ObterPerfilDoCidadaoHandler _obterPerfil;
    private readonly AtualizarPerfilDoCidadaoHandler _atualizarPerfil;
    private readonly ExcluirContaHandler _excluirConta;
    private readonly HabilitarSegundoFatorHandler _habilitarSegundoFator;
    private readonly ConfirmarSegundoFatorHandler _confirmarSegundoFator;
    private readonly RevogarSegundoFatorHandler _revogarSegundoFator;
    private readonly RegenerarCodigosRecuperacaoHandler _regenerarCodigos;

    public ContaController(
        ObterPerfilDoCidadaoHandler obterPerfil,
        AtualizarPerfilDoCidadaoHandler atualizarPerfil,
        ExcluirContaHandler excluirConta,
        HabilitarSegundoFatorHandler habilitarSegundoFator,
        ConfirmarSegundoFatorHandler confirmarSegundoFator,
        RevogarSegundoFatorHandler revogarSegundoFator,
        RegenerarCodigosRecuperacaoHandler regenerarCodigos)
    {
        _obterPerfil = obterPerfil;
        _atualizarPerfil = atualizarPerfil;
        _excluirConta = excluirConta;
        _habilitarSegundoFator = habilitarSegundoFator;
        _confirmarSegundoFator = confirmarSegundoFator;
        _revogarSegundoFator = revogarSegundoFator;
        _regenerarCodigos = regenerarCodigos;
    }

    [HttpGet]
    [ProducesResponseType<PerfilDoCidadao>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Obter(CancellationToken cancellationToken)
    {
        var resultado = await _obterPerfil.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut]
    [ProducesResponseType<PerfilDoCidadao>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(
        AtualizarPerfilDoCidadaoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _atualizarPerfil.ExecutarAsync(entrada, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Excluir(CancellationToken cancellationToken)
    {
        var resultado = await _excluirConta.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost("segundo-fator/habilitar")]
    [HttpPost("totp/habilitar")]
    [HttpPost("totp/enable")]
    [HttpPost("2fa/habilitar")]
    [HttpPost("2fa/enable")]
    [ProducesResponseType<HabilitarSegundoFatorResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> HabilitarSegundoFator(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _habilitarSegundoFator.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost("segundo-fator/confirmar")]
    [HttpPost("totp/confirmar")]
    [HttpPost("totp/confirm")]
    [HttpPost("totp/verify")]
    [HttpPost("2fa/confirmar")]
    [HttpPost("2fa/confirm")]
    [ProducesResponseType<CodigosRecuperacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ConfirmarSegundoFator(
        ConfirmarSegundoFatorEntrada entrada,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        try
        {
            var resultado = await _confirmarSegundoFator.ExecutarAsync(entrada, cancellationToken);

            return resultado.IsSuccess
                ? Ok(resultado.Value)
                : this.ParaProblemDetails(resultado.Errors);
        }
        catch (Exception ex)
        {
            return Problem(title: $"{ex.GetType().FullName}: {ex.Message}", statusCode: 500);
        }
    }

    [HttpDelete("segundo-fator")]
    [HttpDelete("totp")]
    [HttpDelete("totp/revogar")]
    [HttpDelete("totp/disable")]
    [HttpDelete("2fa")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> RevogarSegundoFator(CancellationToken cancellationToken)
    {
        var resultado = await _revogarSegundoFator.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost("segundo-fator/codigos-recuperacao/regenerar")]
    [HttpPost("segundo-fator/regenerar-codigos")]
    [HttpPost("totp/codigos-recuperacao/regenerar")]
    [HttpPost("totp/regenerar-codigos")]
    [HttpPost("totp/recovery-codes/regenerate")]
    [HttpPost("2fa/codigos-recuperacao/regenerar")]
    [HttpPost("segundo-fator/regenerar-codigos-recuperacao")]
    [HttpPost("segundo-fator/regenerar")]
    [HttpPost("segundo-fator/codigos-recuperacao")]
    [ProducesResponseType<CodigosRecuperacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegenerarCodigos(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _regenerarCodigos.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

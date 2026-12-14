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
    [ProducesResponseType<CodigosRecuperacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ConfirmarSegundoFator(
        ConfirmarSegundoFatorEntrada entrada,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";

        var resultado = await _confirmarSegundoFator.ExecutarAsync(entrada, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpDelete("segundo-fator")]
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

using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Emails;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>
/// Confirmação, preferências e descadastro de e-mails (RF-01–RF-03).
/// </summary>
[ApiController]
[Route("api/v1/emails")]
public sealed class EmailsController : ControllerBase
{
    private readonly ConfirmarEmailHandler _confirmar;
    private readonly SolicitarConfirmacaoDeEmailHandler _solicitarConfirmacao;
    private readonly ObterPreferenciasDeEmailHandler _obterPreferencias;
    private readonly AtualizarPreferenciasDeEmailHandler _atualizarPreferencias;
    private readonly DescadastrarEmailHandler _descadastrar;

    public EmailsController(
        ConfirmarEmailHandler confirmar,
        SolicitarConfirmacaoDeEmailHandler solicitarConfirmacao,
        ObterPreferenciasDeEmailHandler obterPreferencias,
        AtualizarPreferenciasDeEmailHandler atualizarPreferencias,
        DescadastrarEmailHandler descadastrar)
    {
        _confirmar = confirmar;
        _solicitarConfirmacao = solicitarConfirmacao;
        _obterPreferencias = obterPreferencias;
        _atualizarPreferencias = atualizarPreferencias;
        _descadastrar = descadastrar;
    }

    [HttpPost("confirmar")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticasDeLimiteDeTaxa.Cadastro)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Confirmar(
        ConfirmarEmailEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _confirmar.ExecutarAsync(entrada.Token, cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost("reenviar-confirmacao")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
    [EnableRateLimiting(PoliticasDeLimiteDeTaxa.Cadastro)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReenviarConfirmacao(CancellationToken cancellationToken)
    {
        var resultado = await _solicitarConfirmacao.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("preferencias")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
    [ProducesResponseType<PreferenciasDeEmailResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterPreferencias(CancellationToken cancellationToken)
    {
        var resultado = await _obterPreferencias.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("preferencias")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
    [ProducesResponseType<PreferenciasDeEmailResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AtualizarPreferencias(
        AtualizarPreferenciasDeEmailEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _atualizarPreferencias.ExecutarAsync(entrada, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("descadastrar")]
    [AllowAnonymous]
    [EnableRateLimiting(PoliticasDeLimiteDeTaxa.ConsultaPublica)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Descadastrar(
        [FromQuery] string? token,
        CancellationToken cancellationToken)
    {
        var resultado = await _descadastrar.ExecutarAsync(token ?? string.Empty, cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }
}

public sealed record ConfirmarEmailEntrada(string Token);

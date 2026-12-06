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
    private readonly AprovarCandidatoHandler _aprovar;
    private readonly CorrigirCandidatoHandler _corrigir;
    private readonly RejeitarCandidatoHandler _rejeitar;

    public ImportacoesController(
        SemearPontosPublicosHandler semear,
        AprovarCandidatoHandler aprovar,
        CorrigirCandidatoHandler corrigir,
        RejeitarCandidatoHandler rejeitar)
    {
        _semear = semear;
        _aprovar = aprovar;
        _corrigir = corrigir;
        _rejeitar = rejeitar;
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

    /// <summary>Aprova um candidato de importação, criando o ponto de coleta correspondente.</summary>
    [HttpPost("{id:guid}/aprovar")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PontoDetalhe>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Aprovar(
        Guid id,
        AprovarCandidatoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _aprovar.ExecutarAsync(
            id,
            entrada ?? new AprovarCandidatoEntrada(),
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Corrige os dados de um candidato de importação pendente.</summary>
    [HttpPut("{id:guid}/correcao")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<CandidatoCorrigidoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Corrigir(
        Guid id,
        CorrigirCandidatoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _corrigir.ExecutarAsync(
            id,
            entrada ?? new CorrigirCandidatoEntrada(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Rejeita um candidato de importação, liberando duplicatas.</summary>
    [HttpPost("{id:guid}/rejeitar")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Rejeitar(
        Guid id,
        RejeitarCandidatoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var motivo = entrada?.Motivo;
        var resultado = await _rejeitar.ExecutarAsync(
            id,
            motivo ?? string.Empty,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }
}
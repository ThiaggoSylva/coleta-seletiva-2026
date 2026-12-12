using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Impacto;
using ColetaSeletiva.Application.Plataforma;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>
/// Área do Administrador da plataforma: fatores de impacto globais e verificação de
/// organizações. Sem organização e sem acesso a dados pessoais (RF-17, RF-20–RF-22; DT-31).
/// </summary>
[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteAdministradorDaPlataforma)]
[Route("api/v1/plataforma")]
public sealed class PlataformaController : ControllerBase
{
    private readonly ListarFatoresDeImpactoHandler _listarFatores;
    private readonly DefinirFatorDeImpactoHandler _definirFator;
    private readonly ListarOrganizacoesParaVerificacaoHandler _listarOrganizacoes;
    private readonly DecidirVerificacaoHandler _decidirVerificacao;

    public PlataformaController(
        ListarFatoresDeImpactoHandler listarFatores,
        DefinirFatorDeImpactoHandler definirFator,
        ListarOrganizacoesParaVerificacaoHandler listarOrganizacoes,
        DecidirVerificacaoHandler decidirVerificacao)
    {
        _listarFatores = listarFatores;
        _definirFator = definirFator;
        _listarOrganizacoes = listarOrganizacoes;
        _decidirVerificacao = decidirVerificacao;
    }

    [HttpGet("fatores-impacto")]
    [ProducesResponseType<IReadOnlyList<FatorDeImpactoResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarFatores(CancellationToken cancellationToken)
    {
        var fatores = await _listarFatores.ExecutarAsync(cancellationToken);
        return Ok(fatores);
    }

    [HttpPost("fatores-impacto")]
    [ProducesResponseType<FatorDeImpactoResposta>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirFator(
        DefinirFatorDeImpactoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirFator.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Created($"/api/v1/plataforma/fatores-impacto/{resultado.Value.Id}", resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("organizacoes")]
    [ProducesResponseType<IReadOnlyList<OrganizacaoParaVerificacaoResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarOrganizacoes(CancellationToken cancellationToken)
    {
        var organizacoes = await _listarOrganizacoes.ExecutarAsync(cancellationToken);
        return Ok(organizacoes);
    }

    /// <summary>
    /// Muda o estado de verificação. Rejeitar e revogar exigem motivo e toda decisão é
    /// auditada (RF-21; RN-10; DT-32).
    /// </summary>
    [HttpPost("organizacoes/{organizacaoId:guid}/verificacao")]
    [ProducesResponseType<VerificacaoDecididaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DecidirVerificacao(
        Guid organizacaoId,
        DecidirVerificacaoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _decidirVerificacao.ExecutarAsync(
            organizacaoId,
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Pontos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
[Route("api/v1/organizacao")]
public sealed class OrganizacaoController : ControllerBase
{
    private readonly ObterPerfilDaOrganizacaoHandler _obterPerfil;
    private readonly AtualizarPerfilDaOrganizacaoHandler _atualizarPerfil;
    private readonly DefinirMunicipiosHandler _definirMunicipios;
    private readonly DefinirPeriodosHandler _definirPeriodos;
    private readonly DefinirTiposHabilitadosHandler _definirTipos;
    private readonly DefinirPublicacaoHandler _definirPublicacao;
    private readonly ListarFatoresDePontosHandler _listarFatores;
    private readonly DefinirFatoresDePontosHandler _definirFatores;

    public OrganizacaoController(
        ObterPerfilDaOrganizacaoHandler obterPerfil,
        AtualizarPerfilDaOrganizacaoHandler atualizarPerfil,
        DefinirMunicipiosHandler definirMunicipios,
        DefinirPeriodosHandler definirPeriodos,
        DefinirTiposHabilitadosHandler definirTipos,
        DefinirPublicacaoHandler definirPublicacao,
        ListarFatoresDePontosHandler listarFatores,
        DefinirFatoresDePontosHandler definirFatores)
    {
        _obterPerfil = obterPerfil;
        _atualizarPerfil = atualizarPerfil;
        _definirMunicipios = definirMunicipios;
        _definirPeriodos = definirPeriodos;
        _definirTipos = definirTipos;
        _definirPublicacao = definirPublicacao;
        _listarFatores = listarFatores;
        _definirFatores = definirFatores;
    }

    [HttpGet("fatores-pontos")]
    [ProducesResponseType<IReadOnlyList<FatorDePontosResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarFatoresDePontos(CancellationToken cancellationToken)
    {
        var resultado = await _listarFatores.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>
    /// Define o fator de um tipo habilitado; o fator anterior é encerrado e substituído,
    /// nunca editado (RF-04; RN-01; DT-45).
    /// </summary>
    [HttpPut("fatores-pontos")]
    [ProducesResponseType<IReadOnlyList<FatorDePontosResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirFatoresDePontos(
        DefinirFatoresDePontosEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirFatores.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet]
    [ProducesResponseType<PerfilDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(CancellationToken cancellationToken)
    {
        var resultado = await _obterPerfil.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut]
    [ProducesResponseType<PerfilDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Atualizar(
        AtualizarPerfilDaOrganizacaoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _atualizarPerfil.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("publicacao")]
    [ProducesResponseType<PublicacaoDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirPublicacao(
        PublicacaoDaOrganizacaoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirPublicacao.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("municipios")]
    [ProducesResponseType<PerfilDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirMunicipios(
        DefinirMunicipiosEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirMunicipios.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("periodos")]
    [ProducesResponseType<PerfilDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DefinirPeriodos(
        DefinirPeriodosEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirPeriodos.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("tipos")]
    [ProducesResponseType<IReadOnlyList<TipoHabilitadoResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarTipos(CancellationToken cancellationToken)
    {
        var resultado = await _obterPerfil.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value.Tipos)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("tipos")]
    [ProducesResponseType<PerfilDaOrganizacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DefinirTipos(
        DefinirTiposHabilitadosEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _definirTipos.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

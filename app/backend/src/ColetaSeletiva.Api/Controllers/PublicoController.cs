using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Catalogo;
using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Application.Fotos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/publico")]
[EnableRateLimiting(PoliticasDeLimiteDeTaxa.ConsultaPublica)]
public sealed class PublicoController : ControllerBase
{
    private readonly BuscarPontosPublicosHandler _buscarPontos;
    private readonly ConsultarMunicipiosHandler _consultarMunicipios;
    private readonly ConsultarCatalogoDeTiposHandler _consultarTipos;
    private readonly ObterFotoPublicaHandler _obterFoto;
    private readonly ListarFotosPublicasHandler _listarFotos;

    public PublicoController(
        BuscarPontosPublicosHandler buscarPontos,
        ConsultarMunicipiosHandler consultarMunicipios,
        ConsultarCatalogoDeTiposHandler consultarTipos,
        ObterFotoPublicaHandler obterFoto,
        ListarFotosPublicasHandler listarFotos)
    {
        _buscarPontos = buscarPontos;
        _consultarMunicipios = consultarMunicipios;
        _consultarTipos = consultarTipos;
        _obterFoto = obterFoto;
        _listarFotos = listarFotos;
    }

    /// <summary>
    /// Foto aprovada do ponto, anônima, com <c>nosniff</c> e cache curto; os demais
    /// estados respondem 404 sem devolver binário (RF-09, RF-10; CA-04; DT-49).
    /// </summary>
    [HttpGet("pontos/{pontoId:guid}/fotos")]
    [ProducesResponseType<IReadOnlyList<FotoDePontoResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ListarFotos(
        Guid pontoId,
        CancellationToken cancellationToken)
    {
        var resultado = await _listarFotos.ExecutarAsync(pontoId, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("pontos/{pontoId:guid}/fotos/{fotoId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ObterFoto(
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken)
    {
        var resultado = await _obterFoto.ExecutarAsync(pontoId, fotoId, cancellationToken);

        if (resultado.IsFailed)
        {
            return this.ParaProblemDetails(resultado.Errors);
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers.CacheControl = "public, max-age=60";

        return File(resultado.Value.Conteudo, resultado.Value.TipoConteudo);
    }

    [HttpPost("pontos/busca")]
    [ProducesResponseType<PaginaDePontosPublicos>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> BuscarPontos(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]
        BuscaPublicaDePontosEntrada? entrada,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "public, max-age=30";

        var resultado = await _buscarPontos.ExecutarAsync(entrada, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("tipos")]
    [ProducesResponseType<IReadOnlyList<TipoResiduoDoCatalogo>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ListarTipos(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "public, max-age=300";

        var tipos = await _consultarTipos.ExecutarAsync(cancellationToken);
        return Ok(tipos);
    }

    [HttpGet("municipios")]
    [ProducesResponseType<IReadOnlyList<MunicipioDoCatalogo>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ListarMunicipios(
        [FromQuery] string? uf,
        [FromQuery] string? texto,
        CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "public, max-age=300";

        var resultado = await _consultarMunicipios.ExecutarAsync(uf, texto, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }
}

using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Rotas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

/// <summary>
/// Montagem, ordenação, coletor e estados da rota (RF-12; RF-13; RN-05; RN-06).
/// </summary>
[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteEquipeDaOrganizacao)]
[Route("api/v1/rotas")]
public sealed class RotasController : ControllerBase
{
    private const string RotaBase = "/api/v1/rotas";

    private readonly MontarRotaHandler _montarRota;
    private readonly ReordenarRotaHandler _reordenarRota;
    private readonly AtribuirColetorDaRotaHandler _atribuirColetor;
    private readonly TransicionarRotaHandler _transicionarRota;
    private readonly ListarRotasHandler _listarRotas;
    private readonly ObterRotaHandler _obterRota;

    public RotasController(
        MontarRotaHandler montarRota,
        ReordenarRotaHandler reordenarRota,
        AtribuirColetorDaRotaHandler atribuirColetor,
        TransicionarRotaHandler transicionarRota,
        ListarRotasHandler listarRotas,
        ObterRotaHandler obterRota)
    {
        _montarRota = montarRota;
        _reordenarRota = reordenarRota;
        _atribuirColetor = atribuirColetor;
        _transicionarRota = transicionarRota;
        _listarRotas = listarRotas;
        _obterRota = obterRota;
    }

    [HttpPost]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Montar(
        MontarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _montarRota.ExecutarAsync(
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Created($"{RotaBase}/{resultado.Value.Id}", resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RotaResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Listar(
        [FromQuery] DateOnly? data,
        [FromQuery] string? periodo,
        CancellationToken cancellationToken)
    {
        var resultado = await _listarRotas.ExecutarAsync(
            new FiltroDeRotas(data, periodo),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Obter(
        Guid id,
        CancellationToken cancellationToken)
    {
        var resultado = await _obterRota.ExecutarAsync(id, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("{id:guid}/ordem")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Reordenar(
        Guid id,
        ReordenarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _reordenarRota.ExecutarAsync(
            id,
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("{id:guid}/coletor")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> AtribuirColetor(
        Guid id,
        AtribuirColetorEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _atribuirColetor.ExecutarAsync(
            id,
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost("{id:guid}/iniciar")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Iniciar(
        Guid id,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        return TransicionarAsync(id, "iniciar", entrada, cancellationToken);
    }

    [HttpPost("{id:guid}/concluir")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Concluir(
        Guid id,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        return TransicionarAsync(id, "concluir", entrada, cancellationToken);
    }

    [HttpPost("{id:guid}/cancelar")]
    [ProducesResponseType<RotaResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public Task<IActionResult> Cancelar(
        Guid id,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        return TransicionarAsync(id, "cancelar", entrada, cancellationToken);
    }

    private async Task<IActionResult> TransicionarAsync(
        Guid id,
        string acao,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _transicionarRota.ExecutarAsync(
            id,
            acao,
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    private Guid ObterCorrelacaoId()
    {
        if (Request.Headers.TryGetValue(
                ResultadoDeErroExtensions.CabecalhoDeCorrelacao,
                out var valores)
            && Guid.TryParse(valores.FirstOrDefault(), out var correlacaoId))
        {
            return correlacaoId;
        }

        return Guid.NewGuid();
    }
}

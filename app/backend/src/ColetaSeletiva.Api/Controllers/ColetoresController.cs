using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Acesso.Coletores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
[Route("api/v1/coletores")]
public sealed class ColetoresController : ControllerBase
{
    private const string RotaBase = "/api/v1/coletores";

    private readonly CriarColetorHandler _criarColetor;
    private readonly ObterColetorHandler _obterColetor;
    private readonly ListarColetoresHandler _listarColetores;
    private readonly EditarColetorHandler _editarColetor;
    private readonly InativarColetorHandler _inativarColetor;

    public ColetoresController(
        CriarColetorHandler criarColetor,
        ObterColetorHandler obterColetor,
        ListarColetoresHandler listarColetores,
        EditarColetorHandler editarColetor,
        InativarColetorHandler inativarColetor)
    {
        _criarColetor = criarColetor;
        _obterColetor = obterColetor;
        _listarColetores = listarColetores;
        _editarColetor = editarColetor;
        _inativarColetor = inativarColetor;
    }

    [HttpPost]
    [ProducesResponseType<ContaDeColetor>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Criar(
        CriarColetorEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _criarColetor.ExecutarAsync(
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Created($"{RotaBase}/{resultado.Value.Id}", resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ContaDeColetor>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Obter(
        Guid id,
        CancellationToken cancellationToken)
    {
        var resultado = await _obterColetor.ExecutarAsync(
            id,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ContaDeColetor>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var resultado = await _listarColetores.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ContaDeColetor>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Editar(
        Guid id,
        EditarColetorEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _editarColetor.ExecutarAsync(
            id,
            entrada,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Inativar(
        Guid id,
        CancellationToken cancellationToken)
    {
        var resultado = await _inativarColetor.ExecutarAsync(
            id,
            ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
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

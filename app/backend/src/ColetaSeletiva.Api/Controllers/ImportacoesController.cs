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
    private readonly ImportarLoteHandler _importar;
    private readonly ObterLoteDeImportacaoHandler _obterLote;
    private readonly ListarCandidatosDeImportacaoHandler _listarCandidatos;
    private readonly AprovarCandidatoHandler _aprovar;
    private readonly CorrigirCandidatoHandler _corrigir;
    private readonly RejeitarCandidatoHandler _rejeitar;

    public ImportacoesController(
        SemearPontosPublicosHandler semear,
        ImportarLoteHandler importar,
        ObterLoteDeImportacaoHandler obterLote,
        ListarCandidatosDeImportacaoHandler listarCandidatos,
        AprovarCandidatoHandler aprovar,
        CorrigirCandidatoHandler corrigir,
        RejeitarCandidatoHandler rejeitar)
    {
        _semear = semear;
        _importar = importar;
        _obterLote = obterLote;
        _listarCandidatos = listarCandidatos;
        _aprovar = aprovar;
        _corrigir = corrigir;
        _rejeitar = rejeitar;
    }

    /// <summary>Importa uma planilha CSV ou XLSX e cria candidatos pendentes.</summary>
    [HttpPost]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<LoteImportacaoResposta>(StatusCodes.Status201Created)]
    [ProducesResponseType<LoteImportacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Importar(
        [FromForm] IFormFile? arquivo,
        CancellationToken cancellationToken)
    {
        if (arquivo is null)
        {
            return this.ParaProblemDetails(
                [new ColetaSeletiva.Application.Erros.ErroDeValidacao("arquivo", "O arquivo é obrigatório.")]);
        }

        var nome = Path.GetFileName(arquivo.FileName);
        await using var conteudo = arquivo.OpenReadStream();
        var resultado = await _importar.ExecutarAsync(
            conteudo,
            nome,
            arquivo.Length,
            cancellationToken);

        if (resultado.IsFailed)
        {
            return this.ParaProblemDetails(resultado.Errors);
        }

        return resultado.Value.LoteJaExistente
            ? Ok(resultado.Value)
            : StatusCode(StatusCodes.Status201Created, resultado.Value);
    }

    /// <summary>Relatório do lote de importação.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<LoteImportacaoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterLote(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _obterLote.ExecutarAsync(id, cancellationToken);
        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Fila de candidatos do lote, paginada e sem dados pessoais.</summary>
    [HttpGet("{id:guid}/candidatos")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PaginaDeCandidatos>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarCandidatos(
        Guid id,
        [FromQuery] string? situacao,
        [FromQuery] int? municipioId,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanho = 20,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _listarCandidatos.ExecutarAsync(
            id,
            situacao,
            municipioId,
            pagina,
            tamanho,
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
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
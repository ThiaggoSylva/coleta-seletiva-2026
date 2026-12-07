using ColetaSeletiva.Api.Erros;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Application.Pontos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ColetaSeletiva.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/pontos")]
public sealed class PontosController : ControllerBase
{
    private readonly ListarPontosHandler _listar;
    private readonly ObterPontoHandler _obter;
    private readonly ListarOpcoesDePontosHandler _opcoes;
    private readonly CriarPontoHandler _criar;
    private readonly AtualizarPontoHandler _atualizar;
    private readonly AlterarStatusPontoHandler _alterarStatus;
    private readonly RetirarPontoHandler _retirar;
    private readonly ObterExtratoDePontosHandler _extrato;
    private readonly ObterLancamentoDoExtratoHandler _lancamentoDoExtrato;
    private readonly ListarFotosDoPontoHandler _listarFotos;
    private readonly EnviarFotoDoPontoHandler _enviarFoto;
    private readonly AprovarFotoDoPontoHandler _aprovarFoto;
    private readonly RejeitarFotoDoPontoHandler _rejeitarFoto;
    private readonly RemoverFotoDoPontoHandler _removerFoto;

    public PontosController(
        ListarPontosHandler listar,
        ObterPontoHandler obter,
        ListarOpcoesDePontosHandler opcoes,
        CriarPontoHandler criar,
        AtualizarPontoHandler atualizar,
        AlterarStatusPontoHandler alterarStatus,
        RetirarPontoHandler retirar,
        ObterExtratoDePontosHandler extrato,
        ObterLancamentoDoExtratoHandler lancamentoDoExtrato,
        ListarFotosDoPontoHandler listarFotos,
        EnviarFotoDoPontoHandler enviarFoto,
        AprovarFotoDoPontoHandler aprovarFoto,
        RejeitarFotoDoPontoHandler rejeitarFoto,
        RemoverFotoDoPontoHandler removerFoto)
    {
        _listar = listar;
        _obter = obter;
        _opcoes = opcoes;
        _criar = criar;
        _atualizar = atualizar;
        _alterarStatus = alterarStatus;
        _retirar = retirar;
        _extrato = extrato;
        _lancamentoDoExtrato = lancamentoDoExtrato;
        _listarFotos = listarFotos;
        _enviarFoto = enviarFoto;
        _aprovarFoto = aprovarFoto;
        _rejeitarFoto = rejeitarFoto;
        _removerFoto = removerFoto;
    }

    /// <summary>Extrato paginado do próprio cidadão, com saldo e nível (RF-07; DT-46).</summary>
    [HttpGet("extrato")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
    [ProducesResponseType<ExtratoDePontosResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ObterExtrato(
        [FromQuery] int pagina = 1,
        [FromQuery] int tamanhoPagina = ObterExtratoDePontosHandler.TamanhoPadraoDaPagina,
        CancellationToken cancellationToken = default)
    {
        var resultado = await _extrato.ExecutarAsync(pagina, tamanhoPagina, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Lançamento do próprio extrato; de outro cidadão responde 404 (RF-07; RNF-04).</summary>
    [HttpGet("extrato/{lancamentoId:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteCidadao)]
    [ProducesResponseType<LancamentoDoExtratoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterLancamentoDoExtrato(
        Guid lancamentoId,
        CancellationToken cancellationToken)
    {
        var resultado = await _lancamentoDoExtrato.ExecutarAsync(
            lancamentoId,
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Fotos do ponto para a equipe da organização (RF-09; DT-48).</summary>
    [HttpGet("{pontoId:guid}/fotos")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteEquipeDaOrganizacao)]
    [ProducesResponseType<IReadOnlyList<FotoDePontoResposta>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListarFotos(
        Guid pontoId,
        CancellationToken cancellationToken)
    {
        var resultado = await _listarFotos.ExecutarAsync(pontoId, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>
    /// Upload de foto pela equipe; nasce Pendente e não aparece no público (RF-09; CA-04; DT-48).
    /// </summary>
    [HttpPost("{pontoId:guid}/fotos")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteEquipeDaOrganizacao)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitesDeFotos.TamanhoMaximoDaRequisicaoEmBytes)]
    [ProducesResponseType<FotoDePontoResposta>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> EnviarFoto(
        Guid pontoId,
        IFormFile arquivo,
        CancellationToken cancellationToken)
    {
        await using var conteudo = arquivo.OpenReadStream();

        var resultado = await _enviarFoto.ExecutarAsync(
            pontoId,
            new EnviarFotoDoPontoEntrada(
                conteudo,
                arquivo.FileName,
                arquivo.ContentType,
                arquivo.Length),
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Created($"/api/v1/pontos/{pontoId}/fotos/{resultado.Value.Id}", resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Aprovação da foto, exclusiva do Administrador (RF-09; DT-49).</summary>
    [HttpPost("{pontoId:guid}/fotos/{fotoId:guid}/aprovar")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<FotoDePontoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AprovarFoto(
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken)
    {
        var resultado = await _aprovarFoto.ExecutarAsync(
            pontoId,
            fotoId,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Rejeição com motivo obrigatório, exclusiva do Administrador (RF-10; DT-49).</summary>
    [HttpPost("{pontoId:guid}/fotos/{fotoId:guid}/rejeitar")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<FotoDePontoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejeitarFoto(
        Guid pontoId,
        Guid fotoId,
        DecidirFotoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _rejeitarFoto.ExecutarAsync(
            pontoId,
            fotoId,
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    /// <summary>Remoção lógica com motivo, exclusiva do Administrador (RF-10; DT-49).</summary>
    [HttpPost("{pontoId:guid}/fotos/{fotoId:guid}/remover")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<FotoDePontoResposta>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemoverFoto(
        Guid pontoId,
        Guid fotoId,
        DecidirFotoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _removerFoto.ExecutarAsync(
            pontoId,
            fotoId,
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<IReadOnlyList<PontoResumo>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var resultado = await _listar.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("opcoes")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteEquipeDaOrganizacao)]
    [ProducesResponseType<IReadOnlyList<OpcaoDePonto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ListarOpcoes(CancellationToken cancellationToken)
    {
        var resultado = await _opcoes.ExecutarAsync(cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PontoDetalhe>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obter(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _obter.ExecutarAsync(id, cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPost]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PontoDetalhe>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Criar(
        CriarPontoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _criar.ExecutarAsync(
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Created($"/api/v1/pontos/{resultado.Value.Id}", resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PontoDetalhe>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(
        Guid id,
        AtualizarPontoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _atualizar.ExecutarAsync(
            id,
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType<PontoDetalhe>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AlterarStatus(
        Guid id,
        AlterarStatusPontoEntrada entrada,
        CancellationToken cancellationToken)
    {
        var resultado = await _alterarStatus.ExecutarAsync(
            id,
            entrada,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? Ok(resultado.Value)
            : this.ParaProblemDetails(resultado.Errors);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = PoliticasDeAcesso.SomenteAdministrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Retirar(Guid id, CancellationToken cancellationToken)
    {
        var resultado = await _retirar.ExecutarAsync(
            id,
            Request.ObterCorrelacaoId(),
            cancellationToken);

        return resultado.IsSuccess
            ? NoContent()
            : this.ParaProblemDetails(resultado.Errors);
    }
}

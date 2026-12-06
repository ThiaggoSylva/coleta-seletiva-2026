using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Consulta paginada do próprio extrato (RF-07; RNF-04; DT-46).
/// </summary>
public sealed class ObterExtratoDePontosHandler
{
    public const int TamanhoPadraoDaPagina = 20;
    public const int TamanhoMaximoDaPagina = 100;

    private readonly ITenantContext _tenantContext;
    private readonly IExtratoDePontos _extrato;

    public ObterExtratoDePontosHandler(
        ITenantContext tenantContext,
        IExtratoDePontos extrato)
    {
        _tenantContext = tenantContext;
        _extrato = extrato;
    }

    public async Task<Result<ExtratoDePontosResposta>> ExecutarAsync(
        int pagina = 1,
        int tamanhoPagina = TamanhoPadraoDaPagina,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ExtratoDePontosResposta>(escopo.Errors);
        }

        var erros = new List<ErroDeValidacao>();

        if (pagina < 1)
        {
            erros.Add(new ErroDeValidacao("pagina", "A página deve ser maior ou igual a 1."));
        }

        var tamanho = tamanhoPagina <= 0 ? TamanhoPadraoDaPagina : tamanhoPagina;
        if (tamanho > TamanhoMaximoDaPagina)
        {
            erros.Add(new ErroDeValidacao(
                "tamanhoPagina",
                $"O tamanho da página deve ser no máximo {TamanhoMaximoDaPagina}."));
        }

        if (erros.Count > 0)
        {
            return Result.Fail<ExtratoDePontosResposta>(erros);
        }

        var extrato = await _extrato.ObterAsync(
            escopo.Value.CidadaoId,
            pagina,
            tamanho,
            cancellationToken);

        return Result.Ok(extrato);
    }
}

/// <summary>
/// Lançamento isolado do próprio cidadão; o de outro responde não encontrado (RF-07; RNF-04).
/// </summary>
public sealed class ObterLancamentoDoExtratoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IExtratoDePontos _extrato;

    public ObterLancamentoDoExtratoHandler(
        ITenantContext tenantContext,
        IExtratoDePontos extrato)
    {
        _tenantContext = tenantContext;
        _extrato = extrato;
    }

    public async Task<Result<LancamentoDoExtratoResposta>> ExecutarAsync(
        Guid lancamentoId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<LancamentoDoExtratoResposta>(escopo.Errors);
        }

        var lancamento = await _extrato.ObterLancamentoAsync(
            escopo.Value.CidadaoId,
            lancamentoId,
            cancellationToken);

        return lancamento is null
            ? Result.Fail<LancamentoDoExtratoResposta>(
                new ErroNaoEncontrado("Lançamento de pontos não encontrado."))
            : Result.Ok(lancamento);
    }
}

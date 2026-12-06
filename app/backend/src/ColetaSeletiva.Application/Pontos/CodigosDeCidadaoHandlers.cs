using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>Código ativo do próprio cidadão, sem dado pessoal (RF-06; DT-47).</summary>
public sealed record CodigoDoCidadaoResposta(
    string Codigo,
    DateTimeOffset GeradoEmUtc);

/// <summary>Resposta mínima da identificação no recebimento em ponto (RF-06; DT-47).</summary>
public sealed record CodigoIdentificadoResposta(
    Guid CidadaoId,
    string Codigo);

public interface ICodigosDeCidadao
{
    /// <summary>
    /// Devolve o código ativo do cidadão e gera um novo quando ainda não existe, sem
    /// alterar o código vigente (RF-06; CA-03).
    /// </summary>
    Task<CodigoDoCidadaoResposta> ObterOuGerarAsync(
        Guid cidadaoId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Invalida o código ativo e grava outro na mesma transação; uma regeneração concorrente
    /// devolve 409 (RF-06; DT-47).
    /// </summary>
    Task<Result<CodigoDoCidadaoResposta>> RegenerarAsync(
        Guid cidadaoId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolve um código ativo para o cidadão dono; código inexistente ou inativo devolve 404
    /// sem revelar dados do cidadão (RF-06; DT-47).
    /// </summary>
    Task<Result<CodigoIdentificadoResposta>> IdentificarAsync(
        string codigo,
        CancellationToken cancellationToken = default);
}

/// <summary>Exibe o código ativo do próprio cidadão (RF-06; DT-47).</summary>
public sealed class ObterCodigoDoCidadaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICodigosDeCidadao _codigos;
    private readonly TimeProvider _relogio;

    public ObterCodigoDoCidadaoHandler(
        ITenantContext tenantContext,
        ICodigosDeCidadao codigos,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _codigos = codigos;
        _relogio = relogio;
    }

    public async Task<Result<CodigoDoCidadaoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<CodigoDoCidadaoResposta>(escopo.Errors);
        }

        var codigo = await _codigos.ObterOuGerarAsync(
            escopo.Value.CidadaoId,
            _relogio.GetUtcNow(),
            cancellationToken);

        return Result.Ok(codigo);
    }
}

/// <summary>Regenera o código do próprio cidadão, invalidando o anterior (RF-06; DT-47).</summary>
public sealed class RegenerarCodigoDoCidadaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICodigosDeCidadao _codigos;
    private readonly TimeProvider _relogio;

    public RegenerarCodigoDoCidadaoHandler(
        ITenantContext tenantContext,
        ICodigosDeCidadao codigos,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _codigos = codigos;
        _relogio = relogio;
    }

    public async Task<Result<CodigoDoCidadaoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<CodigoDoCidadaoResposta>(escopo.Errors);
        }

        return await _codigos.RegenerarAsync(
            escopo.Value.CidadaoId,
            _relogio.GetUtcNow(),
            cancellationToken);
    }
}

/// <summary>
/// Identifica o cidadão pelo código no recebimento em ponto, somente para a equipe da
/// organização e com resposta mínima (RF-06; DT-47).
/// </summary>
public sealed class IdentificarCodigoDoCidadaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ICodigosDeCidadao _codigos;

    public IdentificarCodigoDoCidadaoHandler(
        ITenantContext tenantContext,
        ICodigosDeCidadao codigos)
    {
        _tenantContext = tenantContext;
        _codigos = codigos;
    }

    public async Task<Result<CodigoIdentificadoResposta>> ExecutarAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<CodigoIdentificadoResposta>(escopo.Errors);
        }

        if (string.IsNullOrWhiteSpace(codigo))
        {
            return Result.Fail<CodigoIdentificadoResposta>(
                new ErroNaoEncontrado("Código não encontrado ou inativo."));
        }

        return await _codigos.IdentificarAsync(codigo, cancellationToken);
    }
}

using ColetaSeletiva.Application.Erros;
using FluentResults;

namespace ColetaSeletiva.Application.Acesso.SegundoFator;

public sealed record HabilitarSegundoFatorResposta(
    string Segredo,
    string Chave,
    string Secret,
    string UriDeProvisionamento,
    string Uri,
    string OtpauthUri);

public sealed record CodigosRecuperacaoResposta(
    IReadOnlyList<string> CodigosRecuperacao,
    IReadOnlyList<string> RecoveryCodes,
    IReadOnlyList<string> Codigos);

public sealed record ConfirmarSegundoFatorEntrada(
    string? Codigo = null,
    string? CodigoTotp = null,
    string? CodigoSegundoFator = null,
    string? Code = null,
    string? Token = null,
    string? Totp = null,
    string? Otp = null,
    string? CodigoOtp = null,
    string? TokenSegundoFator = null)
{
    public string? ObterCodigo() =>
        new[] { Codigo, CodigoTotp, CodigoSegundoFator, Code, Token, Totp, Otp, CodigoOtp, TokenSegundoFator }
            .FirstOrDefault(valor => !string.IsNullOrWhiteSpace(valor))?.Trim();
}

public interface ISegundoFatorDeContas
{
    Task<Result<HabilitarSegundoFatorResposta>> HabilitarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task<Result<CodigosRecuperacaoResposta>> ConfirmarAsync(
        Guid usuarioId,
        string codigo,
        CancellationToken cancellationToken = default);

    Task<Result> RevogarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task<Result<CodigosRecuperacaoResposta>> RegenerarCodigosAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);
}

public sealed class HabilitarSegundoFatorHandler
{
    private readonly ColetaSeletiva.Application.Seguranca.ITenantContext _tenantContext;
    private readonly ISegundoFatorDeContas _servico;

    public HabilitarSegundoFatorHandler(
        ColetaSeletiva.Application.Seguranca.ITenantContext tenantContext,
        ISegundoFatorDeContas servico)
    {
        _tenantContext = tenantContext;
        _servico = servico;
    }

    public Task<Result<HabilitarSegundoFatorResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao.EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail<HabilitarSegundoFatorResposta>(escopo.Errors));
        }

        return _servico.HabilitarAsync(escopo.Value.AtorUsuarioId, cancellationToken);
    }
}

public sealed class ConfirmarSegundoFatorHandler
{
    private readonly ColetaSeletiva.Application.Seguranca.ITenantContext _tenantContext;
    private readonly ISegundoFatorDeContas _servico;

    public ConfirmarSegundoFatorHandler(
        ColetaSeletiva.Application.Seguranca.ITenantContext tenantContext,
        ISegundoFatorDeContas servico)
    {
        _tenantContext = tenantContext;
        _servico = servico;
    }

    public Task<Result<CodigosRecuperacaoResposta>> ExecutarAsync(
        ConfirmarSegundoFatorEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var codigo = entrada.ObterCodigo();
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return Task.FromResult(Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeValidacao("codigo", "Informe o código de verificação.")));
        }

        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao.EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail<CodigosRecuperacaoResposta>(escopo.Errors));
        }

        return _servico.ConfirmarAsync(escopo.Value.AtorUsuarioId, codigo!, cancellationToken);
    }
}

public sealed class RevogarSegundoFatorHandler
{
    private readonly ColetaSeletiva.Application.Seguranca.ITenantContext _tenantContext;
    private readonly ISegundoFatorDeContas _servico;

    public RevogarSegundoFatorHandler(
        ColetaSeletiva.Application.Seguranca.ITenantContext tenantContext,
        ISegundoFatorDeContas servico)
    {
        _tenantContext = tenantContext;
        _servico = servico;
    }

    public Task<Result> ExecutarAsync(CancellationToken cancellationToken = default)
    {
        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao.EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail(escopo.Errors));
        }

        return _servico.RevogarAsync(escopo.Value.AtorUsuarioId, cancellationToken);
    }
}

public sealed class RegenerarCodigosRecuperacaoHandler
{
    private readonly ColetaSeletiva.Application.Seguranca.ITenantContext _tenantContext;
    private readonly ISegundoFatorDeContas _servico;

    public RegenerarCodigosRecuperacaoHandler(
        ColetaSeletiva.Application.Seguranca.ITenantContext tenantContext,
        ISegundoFatorDeContas servico)
    {
        _tenantContext = tenantContext;
        _servico = servico;
    }

    public Task<Result<CodigosRecuperacaoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = ColetaSeletiva.Application.PerfilDaOrganizacao.EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Task.FromResult(Result.Fail<CodigosRecuperacaoResposta>(escopo.Errors));
        }

        return _servico.RegenerarCodigosAsync(escopo.Value.AtorUsuarioId, cancellationToken);
    }
}

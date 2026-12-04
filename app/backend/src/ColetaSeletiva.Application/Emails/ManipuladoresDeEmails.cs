using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Domain.Emails;
using FluentResults;
using FluentValidation;

namespace ColetaSeletiva.Application.Emails;

internal static class EscopoDoCidadao
{
    public static Result<Guid> Obter(ITenantContext tenantContext, string mensagem)
    {
        if (!tenantContext.Autenticado)
        {
            return Result.Fail<Guid>(new ErroNaoAutenticado(mensagem));
        }

        if (!tenantContext.EhCidadao)
        {
            return Result.Fail<Guid>(new ErroDeAcessoNegado("O recurso é exclusivo do cidadão."));
        }

        if (!tenantContext.EscopoValido || tenantContext.UsuarioId is not Guid usuarioId)
        {
            return Result.Fail<Guid>(new ErroNaoAutenticado("A sessão não possui um cidadão válido."));
        }

        return Result.Ok(usuarioId);
    }
}

/// <summary>
/// Reenvia o link de confirmação do e-mail do próprio cidadão (RF-01).
/// </summary>
public sealed class SolicitarConfirmacaoDeEmailHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IConfirmacaoDeEmail _confirmacao;

    public SolicitarConfirmacaoDeEmailHandler(
        ITenantContext tenantContext,
        IConfirmacaoDeEmail confirmacao)
    {
        _tenantContext = tenantContext;
        _confirmacao = confirmacao;
    }

    public async Task<Result> ExecutarAsync(CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadao.Obter(
            _tenantContext,
            "É necessário autenticar para solicitar a confirmação.");
        if (escopo.IsFailed)
        {
            return Result.Fail(escopo.Errors);
        }

        return await _confirmacao.SolicitarAsync(escopo.Value, cancellationToken);
    }
}

/// <summary>
/// Confirma o e-mail a partir do token recebido por link (RF-01).
/// </summary>
public sealed class ConfirmarEmailHandler
{
    private readonly IConfirmacaoDeEmail _confirmacao;

    public ConfirmarEmailHandler(IConfirmacaoDeEmail confirmacao)
    {
        _confirmacao = confirmacao;
    }

    public Task<Result> ExecutarAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult(
                Result.Fail(new ErroDeValidacao("token", "Informe o token de confirmação.")));
        }

        return _confirmacao.ConfirmarAsync(token, cancellationToken);
    }
}

public sealed class ObterPreferenciasDeEmailHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IPreferenciasDeEmail _preferencias;

    public ObterPreferenciasDeEmailHandler(
        ITenantContext tenantContext,
        IPreferenciasDeEmail preferencias)
    {
        _tenantContext = tenantContext;
        _preferencias = preferencias;
    }

    public async Task<Result<PreferenciasDeEmailResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadao.Obter(
            _tenantContext,
            "É necessário autenticar para consultar as preferências.");
        if (escopo.IsFailed)
        {
            return Result.Fail<PreferenciasDeEmailResposta>(escopo.Errors);
        }

        return Result.Ok(await _preferencias.ObterAsync(escopo.Value, cancellationToken));
    }
}

public sealed class AtualizarPreferenciasDeEmailHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IPreferenciasDeEmail _preferencias;
    private readonly IValidator<AtualizarPreferenciasDeEmailEntrada> _validador;

    public AtualizarPreferenciasDeEmailHandler(
        ITenantContext tenantContext,
        IPreferenciasDeEmail preferencias,
        IValidator<AtualizarPreferenciasDeEmailEntrada> validador)
    {
        _tenantContext = tenantContext;
        _preferencias = preferencias;
        _validador = validador;
    }

    public async Task<Result<PreferenciasDeEmailResposta>> ExecutarAsync(
        AtualizarPreferenciasDeEmailEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDoCidadao.Obter(
            _tenantContext,
            "É necessário autenticar para alterar as preferências.");
        if (escopo.IsFailed)
        {
            return Result.Fail<PreferenciasDeEmailResposta>(escopo.Errors);
        }

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<PreferenciasDeEmailResposta>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        return await _preferencias.AtualizarAsync(
            escopo.Value,
            entrada.Preferencias,
            cancellationToken);
    }
}

/// <summary>
/// Cancelamento pelo link da mensagem, sem login (RF-03; RNF-01).
/// </summary>
public sealed class DescadastrarEmailHandler
{
    private readonly IPreferenciasDeEmail _preferencias;

    public DescadastrarEmailHandler(IPreferenciasDeEmail preferencias)
    {
        _preferencias = preferencias;
    }

    public Task<Result> ExecutarAsync(string token, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Task.FromResult(
                Result.Fail(new ErroDeValidacao("token", "Informe o token de cancelamento.")));
        }

        return _preferencias.DescadastrarAsync(token, cancellationToken);
    }
}

public sealed record AtualizarPreferenciasDeEmailEntrada(
    IReadOnlyCollection<PreferenciaDeEmailEntrada> Preferencias);

public sealed class AtualizarPreferenciasDeEmailValidator
    : AbstractValidator<AtualizarPreferenciasDeEmailEntrada>
{
    public AtualizarPreferenciasDeEmailValidator()
    {
        RuleFor(entrada => entrada.Preferencias)
            .NotNull()
            .WithMessage("Informe as preferências.")
            .Must(preferencias => preferencias is { Count: > 0 })
            .WithMessage("Informe ao menos uma preferência.")
            .Must(preferencias => preferencias.All(item => PreferenciaDeEmail.EhEventoDeRetirada(item.Tipo)))
            .WithMessage("A preferência contém um evento que não pode ser configurado.")
            .Must(preferencias =>
                preferencias.Select(item => item.Tipo).Distinct().Count() == preferencias.Count)
            .WithMessage("A preferência contém o mesmo evento mais de uma vez.");
    }
}

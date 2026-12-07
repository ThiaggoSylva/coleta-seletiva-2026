using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using FluentValidation;

namespace ColetaSeletiva.Application.Fotos;

public sealed record EnviarFotoDoPontoEntrada(
    Stream? Conteudo,
    string? NomeDoArquivo,
    string? TipoDeclarado,
    long TamanhoBytes);

public sealed class EnviarFotoDoPontoValidator : AbstractValidator<EnviarFotoDoPontoEntrada>
{
    public EnviarFotoDoPontoValidator()
    {
        RuleFor(entrada => entrada.Conteudo)
            .NotNull()
            .WithMessage("Envie o arquivo da foto.");

        RuleFor(entrada => entrada.NomeDoArquivo)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Envie o arquivo da foto.")
            .MaximumLength(LimitesDeFotos.NomeDoArquivoMaxLength)
            .WithMessage(
                $"O nome do arquivo deve ter no máximo {LimitesDeFotos.NomeDoArquivoMaxLength} caracteres.");

        RuleFor(entrada => entrada.TamanhoBytes)
            .GreaterThan(0)
            .WithMessage("O arquivo está vazio.");
    }
}

public sealed record DecidirFotoEntrada(string? Motivo);

public sealed class RejeitarFotoDoPontoValidator : AbstractValidator<DecidirFotoEntrada>
{
    public RejeitarFotoDoPontoValidator()
    {
        RuleFor(entrada => entrada.Motivo)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o motivo da rejeição.")
            .MaximumLength(Domain.Fotos.FotoDePonto.MotivoMaxLength)
            .WithMessage(
                $"O motivo deve ter no máximo {Domain.Fotos.FotoDePonto.MotivoMaxLength} caracteres.");
    }
}

public sealed class RemoverFotoDoPontoValidator : AbstractValidator<DecidirFotoEntrada>
{
    public RemoverFotoDoPontoValidator()
    {
        RuleFor(entrada => entrada.Motivo)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Informe o motivo da remoção.")
            .MaximumLength(Domain.Fotos.FotoDePonto.MotivoMaxLength)
            .WithMessage(
                $"O motivo deve ter no máximo {Domain.Fotos.FotoDePonto.MotivoMaxLength} caracteres.");
    }
}

/// <summary>Lista as fotos do ponto para a equipe da própria organização (RF-09; DT-48).</summary>
public sealed class ListarFotosDoPontoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IFotosDePontos _fotos;

    public ListarFotosDoPontoHandler(ITenantContext tenantContext, IFotosDePontos fotos)
    {
        _tenantContext = tenantContext;
        _fotos = fotos;
    }

    public async Task<Result<IReadOnlyList<FotoDePontoResposta>>> ExecutarAsync(
        Guid pontoId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<FotoDePontoResposta>>(escopo.Errors);
        }

        return await _fotos.ListarAsync(escopo.Value.OrganizacaoId, pontoId, cancellationToken);
    }
}

/// <summary>
/// Upload de foto pela equipe. A foto nasce Pendente e não é publicada (RF-09; CA-04; DT-48).
/// </summary>
public sealed class EnviarFotoDoPontoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<EnviarFotoDoPontoEntrada> _validador;
    private readonly IFotosDePontos _fotos;

    public EnviarFotoDoPontoHandler(
        ITenantContext tenantContext,
        IValidator<EnviarFotoDoPontoEntrada> validador,
        IFotosDePontos fotos)
    {
        _tenantContext = tenantContext;
        _validador = validador;
        _fotos = fotos;
    }

    public async Task<Result<FotoDePontoResposta>> ExecutarAsync(
        Guid pontoId,
        EnviarFotoDoPontoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<FotoDePontoResposta>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<FotoDePontoResposta>(escopo.Errors);
        }

        return await _fotos.EnviarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            pontoId,
            new UploadDeFoto(
                entrada.Conteudo!,
                entrada.NomeDoArquivo!.Trim(),
                entrada.TipoDeclarado,
                entrada.TamanhoBytes),
            correlacaoId,
            cancellationToken);
    }
}

/// <summary>Aprovação exclusiva do Administrador, com auditoria (RF-09; DT-49).</summary>
public sealed class AprovarFotoDoPontoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IFotosDePontos _fotos;

    public AprovarFotoDoPontoHandler(ITenantContext tenantContext, IFotosDePontos fotos)
    {
        _tenantContext = tenantContext;
        _fotos = fotos;
    }

    public async Task<Result<FotoDePontoResposta>> ExecutarAsync(
        Guid pontoId,
        Guid fotoId,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<FotoDePontoResposta>(escopo.Errors);
        }

        return await _fotos.AprovarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            pontoId,
            fotoId,
            correlacaoId,
            cancellationToken);
    }
}

/// <summary>Rejeição com motivo obrigatório, exclusiva do Administrador (RF-10; DT-49).</summary>
public sealed class RejeitarFotoDoPontoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<DecidirFotoEntrada> _validador;
    private readonly IFotosDePontos _fotos;

    public RejeitarFotoDoPontoHandler(
        ITenantContext tenantContext,
        IValidator<DecidirFotoEntrada> validador,
        IFotosDePontos fotos)
    {
        _tenantContext = tenantContext;
        _validador = validador;
        _fotos = fotos;
    }

    public async Task<Result<FotoDePontoResposta>> ExecutarAsync(
        Guid pontoId,
        Guid fotoId,
        DecidirFotoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<FotoDePontoResposta>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<FotoDePontoResposta>(escopo.Errors);
        }

        return await _fotos.RejeitarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            pontoId,
            fotoId,
            entrada.Motivo!.Trim(),
            correlacaoId,
            cancellationToken);
    }
}

/// <summary>Remoção lógica com motivo, exclusiva do Administrador (RF-10; DT-49).</summary>
public sealed class RemoverFotoDoPontoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IValidator<DecidirFotoEntrada> _validador;
    private readonly IFotosDePontos _fotos;

    public RemoverFotoDoPontoHandler(
        ITenantContext tenantContext,
        IValidator<DecidirFotoEntrada> validador,
        IFotosDePontos fotos)
    {
        _tenantContext = tenantContext;
        _validador = validador;
        _fotos = fotos;
    }

    public async Task<Result<FotoDePontoResposta>> ExecutarAsync(
        Guid pontoId,
        Guid fotoId,
        DecidirFotoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<FotoDePontoResposta>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<FotoDePontoResposta>(escopo.Errors);
        }

        return await _fotos.RemoverAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            pontoId,
            fotoId,
            entrada.Motivo!.Trim(),
            correlacaoId,
            cancellationToken);
    }
}

/// <summary>Lista as fotos aprovadas de um ponto publicado, para a galeria pública.</summary>
public sealed class ListarFotosPublicasHandler
{
    private readonly IFotosDePontos _fotos;

    public ListarFotosPublicasHandler(IFotosDePontos fotos)
    {
        _fotos = fotos;
    }

    public Task<Result<IReadOnlyList<FotoDePontoResposta>>> ExecutarAsync(
        Guid pontoId,
        CancellationToken cancellationToken = default)
    {
        return _fotos.ListarPublicasAsync(pontoId, cancellationToken);
    }
}

/// <summary>
/// Foto pública anônima. Somente Aprovada e de ponto publicado é servida; os demais
/// estados respondem como não encontrado (RF-09, RF-10; CA-04; DT-49).
/// </summary>
public sealed class ObterFotoPublicaHandler
{
    private readonly IFotosDePontos _fotos;

    public ObterFotoPublicaHandler(IFotosDePontos fotos)
    {
        _fotos = fotos;
    }

    public Task<Result<ConteudoDaFoto>> ExecutarAsync(
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken = default)
    {
        return _fotos.ObterPublicaAsync(pontoId, fotoId, cancellationToken);
    }
}

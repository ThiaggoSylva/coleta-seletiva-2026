using ColetaSeletiva.Application.Acesso.Equipe;
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using FluentValidation;

namespace ColetaSeletiva.Application.Acesso.Coletores;

public sealed class CriarColetorHandler
{
    private const string CamposRegistrados = "nome,usuario,email,papel,organizacao";

    private readonly ITenantContext _tenantContext;
    private readonly IValidator<CriarColetorEntrada> _validador;
    private readonly IGerenciamentoDeColetores _coletores;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;

    public CriarColetorHandler(
        ITenantContext tenantContext,
        IValidator<CriarColetorEntrada> validador,
        IGerenciamentoDeColetores coletores,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _validador = validador;
        _coletores = coletores;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
    }

    public async Task<Result<ContaDeColetor>> ExecutarAsync(
        CriarColetorEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação do cadastro não pode ser vazia.",
                nameof(correlacaoId));
        }

        var escopo = EscopoDaEquipe.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ContaDeColetor>(escopo.Errors);
        }

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<ContaDeColetor>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        try
        {
            var criacao = await _coletores.CriarAsync(
                escopo.Value.OrganizacaoId,
                entrada,
                cancellationToken);

            if (criacao.IsFailed)
            {
                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail<ContaDeColetor>(criacao.Errors);
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: escopo.Value.OrganizacaoId,
                    AtorUsuarioId: escopo.Value.AtorUsuarioId,
                    Acao: AcoesAuditadas.ColetorCriado,
                    Entidade: EntidadesAuditadas.Usuario,
                    EntidadeId: criacao.Value.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: CamposRegistrados),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return criacao;
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

public sealed class ObterColetorHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IGerenciamentoDeColetores _coletores;
    private readonly IDeteccaoDeAcessoCruzado _deteccao;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly TimeProvider _relogio;

    public ObterColetorHandler(
        ITenantContext tenantContext,
        IGerenciamentoDeColetores coletores,
        IDeteccaoDeAcessoCruzado deteccao,
        IRegistroDeAuditoria auditoria,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _coletores = coletores;
        _deteccao = deteccao;
        _auditoria = auditoria;
        _relogio = relogio;
    }

    public async Task<Result<ContaDeColetor>> ExecutarAsync(
        Guid coletorId,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da consulta não pode ser vazia.",
                nameof(correlacaoId));
        }

        var escopo = EscopoDaEquipe.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ContaDeColetor>(escopo.Errors);
        }

        var resultado = await _coletores.ObterAsync(
            escopo.Value.OrganizacaoId,
            coletorId,
            cancellationToken);

        if (resultado.IsFailed
            && resultado.Errors.OfType<ErroNaoEncontrado>().Any())
        {
            await AuditoriaDeAcessoCruzado.RegistrarSeAplicavelAsync(
                _deteccao,
                _auditoria,
                _relogio,
                escopo.Value.OrganizacaoId,
                escopo.Value.AtorUsuarioId,
                coletorId,
                correlacaoId,
                cancellationToken);
        }

        return resultado;
    }
}

public sealed class ListarColetoresHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IGerenciamentoDeColetores _coletores;

    public ListarColetoresHandler(
        ITenantContext tenantContext,
        IGerenciamentoDeColetores coletores)
    {
        _tenantContext = tenantContext;
        _coletores = coletores;
    }

    public async Task<Result<IReadOnlyList<ContaDeColetor>>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaEquipe.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<ContaDeColetor>>(escopo.Errors);
        }

        return await _coletores.ListarAsync(
            escopo.Value.OrganizacaoId,
            cancellationToken);
    }
}

public sealed class EditarColetorHandler
{
    private const string CamposRegistrados = "nome,usuario,email";

    private readonly ITenantContext _tenantContext;
    private readonly IValidator<EditarColetorEntrada> _validador;
    private readonly IGerenciamentoDeColetores _coletores;
    private readonly IDeteccaoDeAcessoCruzado _deteccao;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;

    public EditarColetorHandler(
        ITenantContext tenantContext,
        IValidator<EditarColetorEntrada> validador,
        IGerenciamentoDeColetores coletores,
        IDeteccaoDeAcessoCruzado deteccao,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _validador = validador;
        _coletores = coletores;
        _deteccao = deteccao;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
    }

    public async Task<Result<ContaDeColetor>> ExecutarAsync(
        Guid coletorId,
        EditarColetorEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da edição não pode ser vazia.",
                nameof(correlacaoId));
        }

        var escopo = EscopoDaEquipe.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ContaDeColetor>(escopo.Errors);
        }

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<ContaDeColetor>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        try
        {
            var atualizacao = await _coletores.AtualizarAsync(
                escopo.Value.OrganizacaoId,
                coletorId,
                entrada,
                cancellationToken);

            if (atualizacao.IsFailed)
            {
                if (atualizacao.Errors.OfType<ErroNaoEncontrado>().Any()
                    && await AuditoriaDeAcessoCruzado.RegistrarSeAplicavelAsync(
                        _deteccao,
                        _auditoria,
                        _relogio,
                        escopo.Value.OrganizacaoId,
                        escopo.Value.AtorUsuarioId,
                        coletorId,
                        correlacaoId,
                        cancellationToken))
                {
                    await transacao.CommitAsync(cancellationToken);
                    return Result.Fail<ContaDeColetor>(atualizacao.Errors);
                }

                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail<ContaDeColetor>(atualizacao.Errors);
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: escopo.Value.OrganizacaoId,
                    AtorUsuarioId: escopo.Value.AtorUsuarioId,
                    Acao: AcoesAuditadas.ColetorEditado,
                    Entidade: EntidadesAuditadas.Usuario,
                    EntidadeId: atualizacao.Value.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: CamposRegistrados),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return atualizacao;
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

public sealed class InativarColetorHandler
{
    private const string CamposRegistrados = "ativo";

    private readonly ITenantContext _tenantContext;
    private readonly IGerenciamentoDeColetores _coletores;
    private readonly IDeteccaoDeAcessoCruzado _deteccao;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;

    public InativarColetorHandler(
        ITenantContext tenantContext,
        IGerenciamentoDeColetores coletores,
        IDeteccaoDeAcessoCruzado deteccao,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _coletores = coletores;
        _deteccao = deteccao;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
    }

    public async Task<Result<ContaDeColetor>> ExecutarAsync(
        Guid coletorId,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da inativação não pode ser vazia.",
                nameof(correlacaoId));
        }

        var escopo = EscopoDaEquipe.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ContaDeColetor>(escopo.Errors);
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        try
        {
            var inativacao = await _coletores.InativarAsync(
                escopo.Value.OrganizacaoId,
                coletorId,
                cancellationToken);

            if (inativacao.IsFailed)
            {
                if (inativacao.Errors.OfType<ErroNaoEncontrado>().Any()
                    && await AuditoriaDeAcessoCruzado.RegistrarSeAplicavelAsync(
                        _deteccao,
                        _auditoria,
                        _relogio,
                        escopo.Value.OrganizacaoId,
                        escopo.Value.AtorUsuarioId,
                        coletorId,
                        correlacaoId,
                        cancellationToken))
                {
                    await transacao.CommitAsync(cancellationToken);
                    return Result.Fail<ContaDeColetor>(inativacao.Errors);
                }

                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail<ContaDeColetor>(inativacao.Errors);
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: escopo.Value.OrganizacaoId,
                    AtorUsuarioId: escopo.Value.AtorUsuarioId,
                    Acao: AcoesAuditadas.ColetorInativado,
                    Entidade: EntidadesAuditadas.Usuario,
                    EntidadeId: inativacao.Value.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: CamposRegistrados),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return inativacao;
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Impacto;

/// <summary>
/// Estimativa de impacto da organização autenticada (RF-18; RN-09; DT-30).
/// </summary>
public sealed class CalcularImpactoDaOrganizacaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IImpactoAmbiental _impacto;

    public CalcularImpactoDaOrganizacaoHandler(
        ITenantContext tenantContext,
        IImpactoAmbiental impacto)
    {
        _tenantContext = tenantContext;
        _impacto = impacto;
    }

    public async Task<Result<RelatorioDeImpactoResposta>> ExecutarAsync(
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default)
    {
        var periodo = PeriodoDeImpacto.Validar(de, ate);
        if (periodo.IsFailed)
        {
            return Result.Fail<RelatorioDeImpactoResposta>(periodo.Errors);
        }

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<RelatorioDeImpactoResposta>(escopo.Errors);
        }

        var relatorio = await _impacto.CalcularAsync(
            escopo.Value.OrganizacaoId,
            de,
            ate,
            cancellationToken);

        return Result.Ok(relatorio);
    }
}

/// <summary>
/// Estimativa agregada exposta na transparência pública, sem dados pessoais (RF-19; RNF-07).
/// </summary>
public sealed class ObterTransparenciaPublicaHandler
{
    private readonly IOrganizacoesPublicas _organizacoes;
    private readonly IImpactoAmbiental _impacto;

    public ObterTransparenciaPublicaHandler(
        IOrganizacoesPublicas organizacoes,
        IImpactoAmbiental impacto)
    {
        _organizacoes = organizacoes;
        _impacto = impacto;
    }

    public async Task<Result<TransparenciaDaOrganizacaoResposta>> ExecutarAsync(
        Guid organizacaoId,
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default)
    {
        var periodo = PeriodoDeImpacto.Validar(de, ate);
        if (periodo.IsFailed)
        {
            return Result.Fail<TransparenciaDaOrganizacaoResposta>(periodo.Errors);
        }

        var transparencia = await _organizacoes.ObterTransparenciaAsync(
            organizacaoId,
            de,
            ate,
            cancellationToken);

        if (transparencia is null)
        {
            return Result.Fail<TransparenciaDaOrganizacaoResposta>(
                new ErroNaoEncontrado("Organização não encontrada na transparência pública."));
        }

        return Result.Ok(transparencia);
    }
}

public sealed class ListarOrganizacoesPublicasHandler
{
    private readonly IOrganizacoesPublicas _organizacoes;

    public ListarOrganizacoesPublicasHandler(IOrganizacoesPublicas organizacoes)
    {
        _organizacoes = organizacoes;
    }

    public Task<IReadOnlyList<OrganizacaoPublicaResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default) =>
        _organizacoes.ListarAsync(cancellationToken);
}

/// <summary>
/// Liga ou desliga a publicação da estimativa de impacto da própria organização (RF-19).
/// </summary>
public sealed class DefinirImpactoPublicoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;
    private readonly IPublicacaoDeImpacto _publicacao;

    public DefinirImpactoPublicoHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IPublicacaoDeImpacto publicacao)
    {
        _tenantContext = tenantContext;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
        _publicacao = publicacao;
    }

    public async Task<Result<ImpactoPublicoResposta>> ExecutarAsync(
        DefinirImpactoPublicoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<ImpactoPublicoResposta>(escopo.Errors);
        }

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da operação não pode ser vazia.",
                nameof(correlacaoId));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);

        try
        {
            var resultado = await _publicacao.DefinirAsync(
                escopo.Value.OrganizacaoId,
                entrada.ImpactoPublico,
                _relogio.GetUtcNow(),
                cancellationToken);

            if (resultado.IsFailed)
            {
                await transacao.RollbackAsync(cancellationToken);
                return resultado;
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: escopo.Value.OrganizacaoId,
                    AtorUsuarioId: escopo.Value.AtorUsuarioId,
                    Acao: AcoesAuditadas.ImpactoPublicoAlterado,
                    Entidade: EntidadesAuditadas.Organizacao,
                    EntidadeId: escopo.Value.OrganizacaoId,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "impactoPublico"),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return resultado;
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

internal static class PeriodoDeImpacto
{
    public const int DiasMaximos = 3660;

    public static Result Validar(DateOnly de, DateOnly ate)
    {
        if (de > ate)
        {
            return Result.Fail(new ErroDeValidacao("de", "A data inicial não pode ser depois da final."));
        }

        if (ate.DayNumber - de.DayNumber > DiasMaximos)
        {
            return Result.Fail(
                new ErroDeValidacao("ate", "O período máximo da estimativa é de 10 anos."));
        }

        return Result.Ok();
    }
}

using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Impacto;
using ColetaSeletiva.Domain.Verificacao;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Impacto;

internal sealed class OrganizacoesPublicasService : IOrganizacoesPublicas, IPublicacaoDeImpacto
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly IImpactoAmbiental _impacto;

    public OrganizacoesPublicasService(
        ColetaSeletivaDbContext dbContext,
        IImpactoAmbiental impacto)
    {
        _dbContext = dbContext;
        _impacto = impacto;
    }

    public async Task<IReadOnlyList<OrganizacaoPublicaResposta>> ListarAsync(
        CancellationToken cancellationToken = default)
    {
        var organizacoes = await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(organizacao => organizacao.Publicada)
            .Select(organizacao => new
            {
                organizacao.Id,
                organizacao.Nome,
                organizacao.Tipo,
                organizacao.ImpactoPublico,
            })
            .ToListAsync(cancellationToken);

        var estados = await ObterEstadosAsync(cancellationToken);

        return organizacoes
            .Select(organizacao => new OrganizacaoPublicaResposta(
                organizacao.Id,
                organizacao.Nome,
                organizacao.Tipo.ToString(),
                estados.GetValueOrDefault(organizacao.Id) == EstadoDeVerificacao.Verificada,
                organizacao.ImpactoPublico))
            .OrderByDescending(organizacao => organizacao.Verificada)
            .ThenBy(organizacao => organizacao.Nome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(organizacao => organizacao.Id)
            .ToList();
    }

    public async Task<TransparenciaDaOrganizacaoResposta?> ObterTransparenciaAsync(
        Guid organizacaoId,
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default)
    {
        var organizacao = await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(item => item.Id == organizacaoId && item.Publicada && item.ImpactoPublico)
            .Select(item => new { item.Id, item.Nome })
            .FirstOrDefaultAsync(cancellationToken);

        if (organizacao is null)
        {
            return null;
        }

        var estado = await _dbContext.VerificacoesDeOrganizacao
            .AsNoTracking()
            .Where(verificacao => verificacao.OrganizacaoId == organizacaoId)
            .OrderByDescending(verificacao => verificacao.OcorridoEmUtc)
            .ThenByDescending(verificacao => verificacao.Id)
            .Select(verificacao => (EstadoDeVerificacao?)verificacao.Estado)
            .FirstOrDefaultAsync(cancellationToken);

        var impacto = await _impacto.CalcularAsync(organizacaoId, de, ate, cancellationToken);

        return new TransparenciaDaOrganizacaoResposta(
            organizacao.Id,
            organizacao.Nome,
            estado == EstadoDeVerificacao.Verificada,
            impacto);
    }

    public async Task<ImpactoPublicoResposta?> ObterAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(organizacao => organizacao.Id == organizacaoId)
            .Select(organizacao => new ImpactoPublicoResposta(
                organizacao.ImpactoPublico,
                organizacao.AtualizadoEmUtc))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Result<ImpactoPublicoResposta>> DefinirAsync(
        Guid organizacaoId,
        bool impactoPublico,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        var organizacao = await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == organizacaoId, cancellationToken);

        if (organizacao is null)
        {
            return Result.Fail<ImpactoPublicoResposta>(
                new ErroNaoEncontrado("Organização não encontrada."));
        }

        organizacao.DefinirImpactoPublico(impactoPublico, agora);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(new ImpactoPublicoResposta(
            organizacao.ImpactoPublico,
            organizacao.AtualizadoEmUtc));
    }

    private async Task<Dictionary<Guid, EstadoDeVerificacao>> ObterEstadosAsync(
        CancellationToken cancellationToken)
    {
        var registros = await _dbContext.VerificacoesDeOrganizacao
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(verificacao => verificacao.OcorridoEmUtc)
            .ThenBy(verificacao => verificacao.Id)
            .Select(verificacao => new { verificacao.OrganizacaoId, verificacao.Estado })
            .ToListAsync(cancellationToken);

        var estados = new Dictionary<Guid, EstadoDeVerificacao>();
        foreach (var registro in registros)
        {
            estados[registro.OrganizacaoId] = registro.Estado;
        }

        return estados;
    }
}

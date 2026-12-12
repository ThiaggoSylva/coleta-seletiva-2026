using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Plataforma;
using ColetaSeletiva.Domain.Verificacao;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Impacto;

internal sealed class VerificacoesDeOrganizacoesService : IVerificacoesDeOrganizacoes
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public VerificacoesDeOrganizacoesService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OrganizacaoParaVerificacaoResposta>> ListarAsync(
        CancellationToken cancellationToken = default)
    {
        var organizacoes = await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Select(organizacao => new
            {
                organizacao.Id,
                organizacao.Nome,
                organizacao.Tipo,
                organizacao.Publicada,
                organizacao.ImpactoPublico,
                organizacao.CriadoEmUtc,
            })
            .ToListAsync(cancellationToken);

        var verificacoes = await _dbContext.VerificacoesDeOrganizacao
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(verificacao => verificacao.OcorridoEmUtc)
            .ThenBy(verificacao => verificacao.Id)
            .Select(verificacao => new
            {
                verificacao.OrganizacaoId,
                verificacao.Estado,
                verificacao.Motivo,
                verificacao.OcorridoEmUtc,
            })
            .ToListAsync(cancellationToken);

        var ultimas = new Dictionary<Guid, (EstadoDeVerificacao Estado, string? Motivo, DateTimeOffset Data)>();
        foreach (var verificacao in verificacoes)
        {
            ultimas[verificacao.OrganizacaoId] = (
                verificacao.Estado,
                verificacao.Motivo,
                verificacao.OcorridoEmUtc);
        }

        return organizacoes
            .Select(organizacao =>
            {
                var ultima = ultimas.GetValueOrDefault(organizacao.Id);
                return new OrganizacaoParaVerificacaoResposta(
                    organizacao.Id,
                    organizacao.Nome,
                    organizacao.Tipo.ToString(),
                    ultima.Estado,
                    ultima.Motivo,
                    ultima.Data == default ? null : ultima.Data,
                    organizacao.CriadoEmUtc,
                    organizacao.Publicada,
                    organizacao.ImpactoPublico);
            })
            .OrderBy(item => item.Estado)
            .ThenBy(item => item.Nome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.OrganizacaoId)
            .ToList();
    }

    public async Task<Result<VerificacaoDecididaResposta>> DecidirAsync(
        Guid organizacaoId,
        EstadoDeVerificacao estado,
        string? motivo,
        Guid atorUsuarioId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        var existe = await _dbContext.Organizacoes
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(organizacao => organizacao.Id == organizacaoId, cancellationToken);

        if (!existe)
        {
            return Result.Fail<VerificacaoDecididaResposta>(
                new ErroNaoEncontrado("Organização não encontrada."));
        }

        var atual = await _dbContext.VerificacoesDeOrganizacao
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(verificacao => verificacao.OrganizacaoId == organizacaoId)
            .OrderByDescending(verificacao => verificacao.OcorridoEmUtc)
            .ThenByDescending(verificacao => verificacao.Id)
            .Select(verificacao => (EstadoDeVerificacao?)verificacao.Estado)
            .FirstOrDefaultAsync(cancellationToken)
            ?? EstadoDeVerificacao.NaoVerificada;

        try
        {
            VerificacaoDaOrganizacao.ValidarTransicao(atual, estado, motivo);
        }
        catch (InvalidOperationException excecao)
        {
            return Result.Fail<VerificacaoDecididaResposta>(
                new ErroDeConflito("transicao_de_verificacao_invalida", excecao.Message));
        }
        catch (ArgumentException excecao)
        {
            return Result.Fail<VerificacaoDecididaResposta>(
                new ErroDeValidacao("motivo", excecao.Message));
        }

        var verificacao = VerificacaoDaOrganizacao.Criar(
            organizacaoId,
            estado,
            motivo,
            atorUsuarioId,
            agora);

        _dbContext.VerificacoesDeOrganizacao.Add(verificacao);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(new VerificacaoDecididaResposta(
            organizacaoId,
            verificacao.Estado,
            verificacao.Motivo,
            verificacao.OcorridoEmUtc));
    }

    public async Task<EstadoDeVerificacao> ObterEstadoAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default)
    {
        var estado = await _dbContext.VerificacoesDeOrganizacao
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(verificacao => verificacao.OrganizacaoId == organizacaoId)
            .OrderByDescending(verificacao => verificacao.OcorridoEmUtc)
            .ThenByDescending(verificacao => verificacao.Id)
            .Select(verificacao => (EstadoDeVerificacao?)verificacao.Estado)
            .FirstOrDefaultAsync(cancellationToken);

        return estado ?? EstadoDeVerificacao.NaoVerificada;
    }
}

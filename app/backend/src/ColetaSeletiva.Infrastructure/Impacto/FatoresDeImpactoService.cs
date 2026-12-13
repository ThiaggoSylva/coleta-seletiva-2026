using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Impacto;
using ColetaSeletiva.Domain.Impacto;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Impacto;

internal sealed class FatoresDeImpactoService : IFatoresDeImpacto
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public FatoresDeImpactoService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FatorDeImpactoResposta>> ListarAsync(
        CancellationToken cancellationToken = default)
    {
        var tipos = await _dbContext.TiposResiduo
            .AsNoTracking()
            .ToDictionaryAsync(tipo => tipo.Id, cancellationToken);

        var fatores = await _dbContext.FatoresDeImpacto
            .AsNoTracking()
            .OrderBy(fator => fator.TipoResiduoId)
            .ThenByDescending(fator => fator.VigenteDe)
            .ThenByDescending(fator => fator.Versao)
            .ToListAsync(cancellationToken);

        return fatores
            .Select(fator => Mapear(fator, tipos.GetValueOrDefault(fator.TipoResiduoId)))
            .ToList();
    }

    public async Task<Result<FatorDeImpactoResposta>> DefinirAsync(
        DefinirFatorDeImpactoEntrada entrada,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        var tipo = await _dbContext.TiposResiduo
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == entrada.TipoResiduoId, cancellationToken);

        if (tipo is null)
        {
            return Result.Fail<FatorDeImpactoResposta>(
                new ErroNaoEncontrado("Tipo de resíduo não encontrado."));
        }

        var existentes = await _dbContext.FatoresDeImpacto
            .Where(fator => fator.TipoResiduoId == entrada.TipoResiduoId)
            .OrderBy(fator => fator.VigenteDe)
            .ToListAsync(cancellationToken);

        if (existentes.Any(fator => fator.Versao == entrada.Versao))
        {
            return Result.Fail<FatorDeImpactoResposta>(
                new ErroDeConflito(
                    "versao_de_fator_duplicada",
                    $"Já existe a versão {entrada.Versao} para este tipo; escolha outra versão."));
        }

        // Um fator aberto anterior é encerrado na véspera; só bloqueia uma vigência que
        // comece na mesma data ou depois e já cubra a nova data de início.
        if (existentes.Any(fator => fator.VigenteDe == entrada.VigenteDe
                || (fator.VigenteDe > entrada.VigenteDe
                    && fator.VigenteEm(entrada.VigenteDe))))
        {
            return Result.Fail<FatorDeImpactoResposta>(
                new ErroDeConflito(
                    "vigencia_de_fator_sobreposta",
                    "Já existe fator com início nessa data ou posterior; informe outra data."));
        }

        var anterior = existentes
            .LastOrDefault(fator => fator.VigenteDe < entrada.VigenteDe);

        anterior?.Encerrar(entrada.VigenteDe.AddDays(-1));

        var novo = FatorDeImpacto.Criar(
            entrada.TipoResiduoId,
            entrada.Valor,
            entrada.Unidade,
            entrada.Fonte,
            entrada.Versao,
            entrada.VigenteDe,
            entrada.VigenteAte,
            agora);

        _dbContext.FatoresDeImpacto.Add(novo);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(Mapear(novo, tipo));
    }

    private static FatorDeImpactoResposta Mapear(
        FatorDeImpacto fator,
        Domain.Entidades.TipoResiduo? tipo) =>
        new(
            fator.Id,
            fator.TipoResiduoId,
            tipo?.Nome ?? string.Empty,
            tipo?.Unidade.ToString() ?? string.Empty,
            fator.Valor,
            fator.Unidade,
            fator.Fonte,
            fator.Versao,
            fator.VigenteDe,
            fator.VigenteAte,
            fator.CriadoEmUtc);
}

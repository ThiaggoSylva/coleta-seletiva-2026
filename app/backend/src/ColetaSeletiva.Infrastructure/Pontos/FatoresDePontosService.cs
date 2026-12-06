using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class FatoresDePontosService : IFatoresDePontos
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public FatoresDePontosService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FatorDePontosResposta>> ListarAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default)
    {
        var fatores = await _dbContext
            .FatoresDePontos
            .AsNoTracking()
            .Where(fator => fator.OrganizacaoId == organizacaoId)
            .OrderBy(fator => fator.TipoResiduoId)
            .ThenByDescending(fator => fator.VigenteDe)
            .ToListAsync(cancellationToken);

        var tipoIds = fatores
            .Select(fator => fator.TipoResiduoId)
            .Distinct()
            .ToList();

        var tipos = await _dbContext
            .TiposResiduo
            .AsNoTracking()
            .Where(tipo => tipoIds.Contains(tipo.Id))
            .ToDictionaryAsync(tipo => tipo.Id, cancellationToken);

        return fatores
            .Select(fator =>
            {
                tipos.TryGetValue(fator.TipoResiduoId, out var tipo);

                return new FatorDePontosResposta(
                    Id: fator.Id,
                    TipoResiduoId: fator.TipoResiduoId,
                    TipoCodigo: tipo?.Codigo ?? string.Empty,
                    TipoNome: tipo?.Nome ?? string.Empty,
                    Unidade: tipo?.Unidade.ToString() ?? string.Empty,
                    Fator: fator.Fator,
                    VigenteDe: fator.VigenteDe,
                    VigenteAte: fator.VigenteAte);
            })
            .ToList();
    }

    public async Task<Result<IReadOnlyList<FatorDePontosResposta>>> DefinirAsync(
        Guid organizacaoId,
        IReadOnlyCollection<FatorDePontosEntrada> fatores,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fatores);

        var tipoIds = fatores
            .Select(fator => fator.TipoResiduoId)
            .Distinct()
            .ToList();

        var habilitados = await _dbContext
            .OrganizacaoTipos
            .AsNoTracking()
            .Where(vinculo => vinculo.OrganizacaoId == organizacaoId
                && tipoIds.Contains(vinculo.TipoResiduoId))
            .Select(vinculo => vinculo.TipoResiduoId)
            .ToListAsync(cancellationToken);

        var naoHabilitados = tipoIds.Except(habilitados).ToList();
        if (naoHabilitados.Count > 0)
        {
            return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(
                new ErroDeValidacao(
                    "fatores",
                    "Só é possível configurar fator para tipo habilitado na organização."));
        }

        var existentes = await _dbContext
            .FatoresDePontos
            .Where(fator => fator.OrganizacaoId == organizacaoId
                && tipoIds.Contains(fator.TipoResiduoId))
            .OrderBy(fator => fator.VigenteDe)
            .ToListAsync(cancellationToken);

        foreach (var entrada in fatores)
        {
            var doTipo = existentes
                .Where(fator => fator.TipoResiduoId == entrada.TipoResiduoId)
                .ToList();

            if (doTipo.Any(fator => fator.VigenteDe == entrada.VigenteDe))
            {
                return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(
                    new ErroDeConflito(
                        CodigosDeErro.EstadoInvalido,
                        $"Já existe fator iniciando em {entrada.VigenteDe:yyyy-MM-dd} para o tipo."
                        + " Informe uma data posterior para substituí-lo."));
            }

            if (doTipo.Any(fator => fator.VigenteDe > entrada.VigenteDe))
            {
                return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(
                    new ErroDeConflito(
                        CodigosDeErro.EstadoInvalido,
                        "A vigência informada conflita com um fator posterior do mesmo tipo."
                        + " A substituição só pode ser feita a partir do fator mais recente."));
            }

            // O fator anterior em aberto é encerrado na véspera e permanece com o valor usado
            // nos lançamentos já gerados (RF-04; RN-01; DT-45).
            var anterior = doTipo.LastOrDefault(fator => fator.VigenteDe < entrada.VigenteDe);
            if (anterior is not null
                && (anterior.VigenteAte is null || anterior.VigenteAte >= entrada.VigenteDe))
            {
                anterior.Encerrar(entrada.VigenteDe.AddDays(-1));
            }

            var novo = FatorDePontos.Criar(
                organizacaoId,
                entrada.TipoResiduoId,
                entrada.Fator,
                entrada.VigenteDe,
                vigenteAte: null,
                agora);

            _dbContext.FatoresDePontos.Add(novo);
            existentes.Add(novo);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(await ListarAsync(organizacaoId, cancellationToken));
    }
}

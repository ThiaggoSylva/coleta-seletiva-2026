using ColetaSeletiva.Application.Impacto;
using ColetaSeletiva.Domain.Impacto;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Impacto;

internal sealed class ImpactoAmbientalService : IImpactoAmbiental
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public ImpactoAmbientalService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RelatorioDeImpactoResposta> CalcularAsync(
        Guid organizacaoId,
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default)
    {
        var volumes = await _dbContext.RegistrosDeVolume
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(volume => volume.OrganizacaoId == organizacaoId
                && volume.DataLocal >= de
                && volume.DataLocal <= ate)
            .Select(volume => new
            {
                volume.TipoResiduoId,
                volume.Quantidade,
                volume.DataLocal,
            })
            .ToListAsync(cancellationToken);

        var tipos = await _dbContext.TiposResiduo
            .AsNoTracking()
            .ToDictionaryAsync(tipo => tipo.Id, cancellationToken);

        var fatores = await _dbContext.FatoresDeImpacto
            .AsNoTracking()
            .Where(fator => fator.VigenteDe <= ate
                && (fator.VigenteAte == null || fator.VigenteAte >= de))
            .OrderByDescending(fator => fator.VigenteDe)
            .ThenByDescending(fator => fator.Versao)
            .ToListAsync(cancellationToken);

        var porTipo = fatores
            .GroupBy(fator => fator.TipoResiduoId)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.ToList());

        var itens = new Dictionary<ChaveDeImpacto, decimal>();
        var quantidades = new Dictionary<ChaveDeImpacto, decimal>();
        var semFator = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var volume in volumes)
        {
            var fator = porTipo.TryGetValue(volume.TipoResiduoId, out var lista)
                ? lista.FirstOrDefault(item => item.VigenteEm(volume.DataLocal))
                : null;

            if (fator is null)
            {
                var nome = tipos.TryGetValue(volume.TipoResiduoId, out var tipo)
                    ? tipo.Nome
                    : volume.TipoResiduoId.ToString();
                semFator.Add(nome);
                continue;
            }

            var chave = new ChaveDeImpacto(
                volume.TipoResiduoId,
                fator.Unidade,
                fator.Fonte,
                fator.Versao,
                fator.Valor);

            quantidades[chave] = quantidades.GetValueOrDefault(chave) + volume.Quantidade;
            itens[chave] = itens.GetValueOrDefault(chave)
                + decimal.Round(volume.Quantidade * fator.Valor, 6);
        }

        var resultado = itens
            .Select(par => new ItemDeImpactoResposta(
                par.Key.TipoResiduoId,
                tipos.TryGetValue(par.Key.TipoResiduoId, out var tipo)
                    ? tipo.Nome
                    : string.Empty,
                par.Key.Unidade,
                decimal.Round(quantidades[par.Key], 3),
                par.Key.Fator,
                decimal.Round(par.Value, 6),
                par.Key.Fonte,
                par.Key.Versao))
            .OrderBy(item => item.TipoNome, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Versao)
            .ToList();

        var totais = resultado
            .GroupBy(item => item.Unidade)
            .Select(grupo => new TotalDeImpactoPorUnidade(
                grupo.Key,
                decimal.Round(grupo.Sum(item => item.Impacto), 6)))
            .OrderBy(total => total.Unidade, StringComparer.Ordinal)
            .ToList();

        return new RelatorioDeImpactoResposta(
            de,
            ate,
            resultado,
            totais,
            semFator.OrderBy(nome => nome, StringComparer.OrdinalIgnoreCase).ToList());
    }

    private readonly record struct ChaveDeImpacto(
        Guid TipoResiduoId,
        string Unidade,
        string Fonte,
        int Versao,
        decimal Fator);
}

using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

/// <summary>
/// Semeia as faixas de nível a partir da configuração da plataforma (RF-07; RN-04; DT-46).
/// A execução é idempotente: reaplica nome e mínimo pela ordem e só grava o que mudou.
/// Faixas acima da quantidade configurada são removidas; configuração vazia não semeia nada.
/// </summary>
public static class FaixaDeNivelSeeder
{
    public static async Task GarantirFaixasAsync(
        ColetaSeletivaDbContext dbContext,
        ConfiguracaoDeNiveis configuracao,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(configuracao);

        // Configuração inválida falha antes de qualquer gravação.
        configuracao.Validar();

        if (configuracao.Faixas.Count == 0)
        {
            return;
        }

        var existentes = await dbContext
            .FaixasDeNivel
            .OrderBy(faixa => faixa.Ordem)
            .ToListAsync(cancellationToken);

        var excedentes = existentes
            .Where(faixa => faixa.Ordem > configuracao.Faixas.Count)
            .ToList();

        if (excedentes.Count > 0)
        {
            dbContext.FaixasDeNivel.RemoveRange(excedentes);
        }

        for (var indice = 0; indice < configuracao.Faixas.Count; indice++)
        {
            var ordem = indice + 1;
            var configurada = configuracao.Faixas[indice];
            var existente = existentes.FirstOrDefault(faixa => faixa.Ordem == ordem);

            if (existente is null)
            {
                dbContext.FaixasDeNivel.Add(
                    FaixaDeNivel.Criar(configurada.Nome, configurada.PontosMinimos, ordem));
                continue;
            }

            existente.Atualizar(configurada.Nome, configurada.PontosMinimos);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

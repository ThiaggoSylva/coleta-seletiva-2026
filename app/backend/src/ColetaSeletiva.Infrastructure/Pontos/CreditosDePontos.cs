using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class CreditosDePontos : ICreditosDePontos
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public CreditosDePontos(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AdicionarCreditoDoVolumeAsync(
        RegistroDeVolume volume,
        Guid? cidadaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(volume);

        // Sem cidadão identificado não há pontos (RN-03); ajustes corrigem, não creditam.
        if (cidadaoId is not Guid cidadao || cidadao == Guid.Empty)
        {
            return;
        }

        if (volume.Origem == OrigemDoVolume.Ajuste || volume.Quantidade <= 0)
        {
            return;
        }

        var fator = await _dbContext
            .FatoresDePontos
            .AsNoTracking()
            .Where(item => item.OrganizacaoId == volume.OrganizacaoId
                && item.TipoResiduoId == volume.TipoResiduoId
                && item.VigenteDe <= volume.DataLocal
                && (item.VigenteAte == null || item.VigenteAte >= volume.DataLocal))
            .OrderByDescending(item => item.VigenteDe)
            .FirstOrDefaultAsync(cancellationToken);

        // Tipo sem fator vigente não gera pontos e não impede o registro (RF-04).
        if (fator is null)
        {
            return;
        }

        _dbContext.LancamentosDePontos.Add(
            LancamentoDePontos.CriarCredito(
                cidadao,
                volume.OrganizacaoId,
                volume.Id,
                volume.Quantidade,
                fator.Fator,
                volume.OcorridoEmUtc));
    }
}

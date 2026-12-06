using ColetaSeletiva.Domain.Retiradas;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Crédito de pontos de um registro de volume (RF-05; RN-01; DT-45).
/// A implementação apenas acrescenta o lançamento ao contexto: quem chama
/// persiste o volume e o lançamento no mesmo SaveChanges, na mesma transação.
/// </summary>
public interface ICreditosDePontos
{
    Task AdicionarCreditoDoVolumeAsync(
        RegistroDeVolume volume,
        Guid? cidadaoId,
        CancellationToken cancellationToken = default);
}

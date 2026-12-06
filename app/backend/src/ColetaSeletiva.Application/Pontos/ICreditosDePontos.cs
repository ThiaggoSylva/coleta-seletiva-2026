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

    /// <summary>
    /// Corrige os pontos do registro original depois de um ajuste de volume (RF-08;
    /// RN-02; DT-45). A implementação acrescenta os lançamentos de correção e de
    /// pendência ao contexto: quem chama persiste tudo no mesmo SaveChanges e na
    /// mesma transação do ajuste.
    /// </summary>
    Task AdicionarCorrecaoDoAjusteAsync(
        RegistroDeVolume original,
        RegistroDeVolume ajuste,
        decimal totalAposAjuste,
        CancellationToken cancellationToken = default);
}

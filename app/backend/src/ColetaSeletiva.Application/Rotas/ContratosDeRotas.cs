using FluentResults;

namespace ColetaSeletiva.Application.Rotas;

/// <summary>Item da rota com os dados necessários à execução pelo coletor (RF-12).</summary>
public sealed record ItemDaRotaResposta(
    Guid SolicitacaoDeRetiradaId,
    int Ordem,
    string OrigemDaOrdem,
    bool Ativa,
    string? NomeCidadao,
    string? TelefoneCidadao,
    string MunicipioNome,
    string Bairro,
    string Rua,
    string Numero);

/// <summary>Rota de coleta com estado, versão e itens ordenados (RF-12; RF-13; DT-28).</summary>
public sealed record RotaResposta(
    Guid Id,
    DateOnly Data,
    string Periodo,
    Guid? ColetorUsuarioId,
    string Estado,
    string Versao,
    DateTimeOffset CriadoEmUtc,
    DateTimeOffset AtualizadoEmUtc,
    IReadOnlyList<ItemDaRotaResposta> Itens);

public sealed record CoordenadaDeRetiradaEntrada(
    Guid SolicitacaoDeRetiradaId,
    double Latitude,
    double Longitude);

/// <summary>
/// Montagem da rota da janela. As coordenadas são opcionais e servem apenas
/// para a sugestão de ordem; sem elas a retirada vai ao final (RN-05).
/// </summary>
public sealed record MontarRotaEntrada(
    DateOnly Data,
    string Periodo,
    Guid? ColetorUsuarioId = null,
    IReadOnlyList<CoordenadaDeRetiradaEntrada>? Coordenadas = null);

public sealed record OrdemDeItemEntrada(Guid SolicitacaoDeRetiradaId, int Ordem);

public sealed record ReordenarRotaEntrada(
    string Versao,
    IReadOnlyList<OrdemDeItemEntrada> Itens);

public sealed record AtribuirColetorEntrada(Guid ColetorUsuarioId, string Versao);

public sealed record TransicionarRotaEntrada(string Versao);

public sealed record FiltroDeRotas(DateOnly? Data = null, string? Periodo = null);

public interface IRotas
{
    Task<IReadOnlyList<RotaResposta>> ListarAsync(
        Guid organizacaoId,
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> ObterAsync(
        Guid organizacaoId,
        Guid rotaId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RotaResposta>> ListarDoColetorAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> ObterDoColetorAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        Guid rotaId,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> MontarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        MontarRotaEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> ReordenarAsync(
        Guid organizacaoId,
        Guid rotaId,
        ReordenarRotaEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> AtribuirColetorAsync(
        Guid organizacaoId,
        Guid rotaId,
        AtribuirColetorEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result<RotaResposta>> TransicionarAsync(
        Guid organizacaoId,
        Guid rotaId,
        string acao,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken = default);
}

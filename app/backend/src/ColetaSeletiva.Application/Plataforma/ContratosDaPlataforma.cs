using ColetaSeletiva.Domain.Verificacao;

namespace ColetaSeletiva.Application.Plataforma;

public sealed record OrganizacaoParaVerificacaoResposta(
    Guid OrganizacaoId,
    string Nome,
    string Tipo,
    EstadoDeVerificacao Estado,
    string? Motivo,
    DateTimeOffset? DecididoEmUtc,
    DateTimeOffset CriadoEmUtc,
    bool Publicada,
    bool ImpactoPublico);

public sealed record DecidirVerificacaoEntrada(EstadoDeVerificacao Estado, string? Motivo);

public sealed record VerificacaoDecididaResposta(
    Guid OrganizacaoId,
    EstadoDeVerificacao Estado,
    string? Motivo,
    DateTimeOffset DecididoEmUtc);

public interface IVerificacoesDeOrganizacoes
{
    Task<IReadOnlyList<OrganizacaoParaVerificacaoResposta>> ListarAsync(
        CancellationToken cancellationToken = default);

    Task<FluentResults.Result<VerificacaoDecididaResposta>> DecidirAsync(
        Guid organizacaoId,
        EstadoDeVerificacao estado,
        string? motivo,
        Guid atorUsuarioId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);

    Task<EstadoDeVerificacao> ObterEstadoAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default);
}

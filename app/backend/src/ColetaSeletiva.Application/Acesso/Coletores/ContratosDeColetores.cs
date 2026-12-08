using FluentResults;

namespace ColetaSeletiva.Application.Acesso.Coletores;

public sealed record ContaDeColetor(
    Guid Id,
    string Nome,
    string Usuario,
    string Email,
    bool Ativo,
    bool TrocaSenhaPendente);

public sealed record CriarColetorEntrada(
    string Nome,
    string Usuario,
    string Email,
    string Senha);

public sealed record EditarColetorEntrada(
    string Nome,
    string Usuario,
    string Email);

public interface IGerenciamentoDeColetores
{
    Task<Result<ContaDeColetor>> CriarAsync(
        Guid organizacaoId,
        CriarColetorEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result<ContaDeColetor>> ObterAsync(
        Guid organizacaoId,
        Guid coletorId,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ContaDeColetor>>> ListarAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default);

    Task<Result<ContaDeColetor>> AtualizarAsync(
        Guid organizacaoId,
        Guid coletorId,
        EditarColetorEntrada entrada,
        CancellationToken cancellationToken = default);

    Task<Result<ContaDeColetor>> InativarAsync(
        Guid organizacaoId,
        Guid coletorId,
        CancellationToken cancellationToken = default);
}

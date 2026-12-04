using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Emails;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Preferências de e-mail do cidadão e opt-out por link (RF-03; RNF-01).
/// </summary>
internal sealed class PreferenciasDeEmailService : IPreferenciasDeEmail
{
    private static readonly TipoDeEmail[] EventosConfiguraveis =
    [
        TipoDeEmail.RetiradaAgendada,
        TipoDeEmail.RetiradaReagendada,
        TipoDeEmail.RetiradaRecusada,
        TipoDeEmail.RetiradaColetada,
        TipoDeEmail.RetiradaNaoRealizada,
    ];

    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly ITokensDeEmail _tokens;
    private readonly TimeProvider _relogio;

    public PreferenciasDeEmailService(
        ColetaSeletivaDbContext dbContext,
        ITokensDeEmail tokens,
        TimeProvider relogio)
    {
        _dbContext = dbContext;
        _tokens = tokens;
        _relogio = relogio;
    }

    public async Task<PreferenciasDeEmailResposta> ObterAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _dbContext
            .Usuarios
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstAsync(item => item.Id == usuarioId, cancellationToken);

        var preferencias = await _dbContext
            .PreferenciasDeEmail
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(item => item.UsuarioId == usuarioId)
            .ToListAsync(cancellationToken);

        var respostas = EventosConfiguraveis
            .Select(tipo => new PreferenciaDeEmailResposta(
                tipo,
                preferencias.FirstOrDefault(item => item.Tipo == tipo)?.Ativo ?? true))
            .ToList();

        return new PreferenciasDeEmailResposta(
            usuario.Email ?? string.Empty,
            usuario.EmailConfirmado,
            respostas);
    }

    public async Task<Result<PreferenciasDeEmailResposta>> AtualizarAsync(
        Guid usuarioId,
        IReadOnlyCollection<PreferenciaDeEmailEntrada> entradas,
        CancellationToken cancellationToken = default)
    {
        var usuarioExiste = await _dbContext
            .Usuarios
            .IgnoreQueryFilters()
            .AnyAsync(item => item.Id == usuarioId, cancellationToken);

        if (!usuarioExiste)
        {
            return Result.Fail<PreferenciasDeEmailResposta>(
                new ErroNaoEncontrado("Cidadão não encontrado."));
        }

        var agora = _relogio.GetUtcNow();
        var existentes = await _dbContext
            .PreferenciasDeEmail
            .IgnoreQueryFilters()
            .Where(item => item.UsuarioId == usuarioId)
            .ToListAsync(cancellationToken);

        foreach (var entrada in entradas)
        {
            var existente = existentes.FirstOrDefault(item => item.Tipo == entrada.Tipo);
            if (existente is null)
            {
                _dbContext.PreferenciasDeEmail.Add(
                    PreferenciaDeEmail.Criar(usuarioId, entrada.Tipo, entrada.Ativo, agora));
                continue;
            }

            existente.Definir(entrada.Ativo, agora);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(await ObterAsync(usuarioId, cancellationToken));
    }

    public async Task<Result> DescadastrarAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (!_tokens.TentarLerDescadastro(token, out var usuarioId, out var tipo))
        {
            return Result.Fail(
                new ErroNaoEncontrado("Link de cancelamento inválido ou expirado."));
        }

        var agora = _relogio.GetUtcNow();
        var preferencia = await _dbContext
            .PreferenciasDeEmail
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                item => item.UsuarioId == usuarioId && item.Tipo == tipo,
                cancellationToken);

        if (preferencia is null)
        {
            _dbContext.PreferenciasDeEmail.Add(
                PreferenciaDeEmail.Criar(usuarioId, tipo, ativo: false, agora));
        }
        else
        {
            preferencia.Definir(ativo: false, agora);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }

    internal static bool AtivoPorPadrao(TipoDeEmail tipo) => EventosConfiguraveis.Contains(tipo);
}

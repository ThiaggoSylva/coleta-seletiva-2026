using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Emails;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Envia o link de confirmação no cadastro e confirma o e-mail pelo token
/// (RF-01; DT-24).
/// </summary>
internal sealed class ConfirmacaoDeEmailService : IConfirmacaoDeEmail
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly ITokensDeEmail _tokens;
    private readonly OpcoesDeEmail _opcoes;
    private readonly TimeProvider _relogio;

    public ConfirmacaoDeEmailService(
        ColetaSeletivaDbContext dbContext,
        ITokensDeEmail tokens,
        OpcoesDeEmail opcoes,
        TimeProvider relogio)
    {
        _dbContext = dbContext;
        _tokens = tokens;
        _opcoes = opcoes;
        _relogio = relogio;
    }

    public async Task<Result> SolicitarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _dbContext
            .Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == usuarioId, cancellationToken);

        if (usuario is null)
        {
            return Result.Fail(new ErroNaoEncontrado("Cidadão não encontrado."));
        }

        if (usuario.EmailConfirmado)
        {
            return Result.Ok();
        }

        if (string.IsNullOrWhiteSpace(usuario.Email))
        {
            return Result.Fail(new ErroDeValidacao("email", "O cadastro não possui e-mail."));
        }

        var agora = _relogio.GetUtcNow();
        await InvalidarPendentesAsync(usuarioId, agora, cancellationToken);

        var token = _tokens.GerarTokenDeConfirmacao();
        var hash = _tokens.HashDeConfirmacao(token);

        _dbContext.ConfirmacoesDeEmail.Add(
            ConfirmacaoDeEmail.Criar(usuarioId, hash, agora + _opcoes.ValidadeDaConfirmacao, agora));

        var link = $"{_opcoes.BaseUrl.TrimEnd('/')}/acesso/confirmar-email?token={Uri.EscapeDataString(token)}";
        var (assunto, texto, html) = TemplatesDeEmail.Confirmacao(
            usuario.Nome,
            link,
            _opcoes.ValidadeDaConfirmacao);

        _dbContext.MensagensEmail.Add(
            MensagemEmail.Criar(
                usuarioId,
                usuario.Email,
                TipoDeEmail.ConfirmacaoDeEmail,
                usuarioId,
                $"confirmacao:{usuarioId:N}:{hash[..16]}",
                assunto,
                texto,
                html,
                agora));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }

    public async Task<Result> ConfirmarAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        var hash = _tokens.HashDeConfirmacao(token);
        var agora = _relogio.GetUtcNow();

        var confirmacao = await _dbContext
            .ConfirmacoesDeEmail
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.TokenHash == hash, cancellationToken);

        if (confirmacao is null || !confirmacao.Pendente)
        {
            return Result.Fail(
                new ErroNaoEncontrado("Link de confirmação inválido ou já utilizado."));
        }

        if (confirmacao.Expirou(agora))
        {
            return Result.Fail(
                new ErroDeValidacao(
                    "token",
                    "O link de confirmação expirou. Solicite um novo envio."));
        }

        var usuario = await _dbContext
            .Usuarios
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == confirmacao.UsuarioId, cancellationToken);

        if (usuario is null)
        {
            return Result.Fail(new ErroNaoEncontrado("Cidadão não encontrado."));
        }

        usuario.EmailConfirmado = true;
        usuario.AtualizadoEmUtc = agora;
        confirmacao.Confirmar(agora);
        await InvalidarPendentesAsync(usuario.Id, agora, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok();
    }

    private async Task InvalidarPendentesAsync(
        Guid usuarioId,
        DateTimeOffset agora,
        CancellationToken cancellationToken)
    {
        var pendentes = await _dbContext
            .ConfirmacoesDeEmail
            .IgnoreQueryFilters()
            .Where(item =>
                item.UsuarioId == usuarioId
                && item.ConfirmadaEmUtc == null
                && item.InvalidadaEmUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var pendente in pendentes)
        {
            pendente.Invalidar(agora);
        }
    }
}

using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Domain.Emails;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Grava na outbox o e-mail de um evento de retirada, respeitando confirmação
/// e preferência do cidadão (RF-02, RF-03; RNF-01, RNF-04).
/// Nunca recebe endereço ou telefone: só o título e a mensagem já públicos.
/// </summary>
internal sealed class EmailsDeEventoService
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly ITokensDeEmail _tokens;
    private readonly OpcoesDeEmail _opcoes;

    public EmailsDeEventoService(
        ColetaSeletivaDbContext dbContext,
        ITokensDeEmail tokens,
        OpcoesDeEmail opcoes)
    {
        _dbContext = dbContext;
        _tokens = tokens;
        _opcoes = opcoes;
    }

    public async Task AdicionarAsync(
        SolicitacaoDeRetirada solicitacao,
        TipoDeNotificacao tipo,
        string titulo,
        string mensagem,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        if (!TentarMapear(tipo, out var tipoDeEmail))
        {
            return;
        }

        var cidadao = await _dbContext
            .Usuarios
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(usuario => usuario.Id == solicitacao.CidadaoId)
            .Select(usuario => new { usuario.Email, usuario.EmailConfirmado, usuario.Nome })
            .FirstOrDefaultAsync(cancellationToken);

        if (cidadao is null
            || !cidadao.EmailConfirmado
            || string.IsNullOrWhiteSpace(cidadao.Email))
        {
            return;
        }

        var preferencia = await _dbContext
            .PreferenciasDeEmail
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.UsuarioId == solicitacao.CidadaoId && item.Tipo == tipoDeEmail,
                cancellationToken);

        if (preferencia is not null && !preferencia.Ativo)
        {
            return;
        }

        var chave = $"solicitacao:{solicitacao.Id:N}:{tipoDeEmail}";
        var jaEnfileirado = await _dbContext
            .MensagensEmail
            .IgnoreQueryFilters()
            .AnyAsync(item => item.ChaveDeIdempotencia == chave, cancellationToken);

        if (jaEnfileirado)
        {
            return;
        }

        var descadastro = _tokens.GerarTokenDeDescadastro(solicitacao.CidadaoId, tipoDeEmail);
        var link = $"{_opcoes.BaseUrl.TrimEnd('/')}/emails/descadastrar?token={Uri.EscapeDataString(descadastro)}";
        var (assunto, texto, html) = TemplatesDeEmail.EventoDeRetirada(
            tipoDeEmail,
            titulo,
            mensagem,
            link);

        _dbContext.MensagensEmail.Add(
            MensagemEmail.Criar(
                solicitacao.CidadaoId,
                cidadao.Email,
                tipoDeEmail,
                solicitacao.Id,
                chave,
                assunto,
                texto,
                html,
                agora));
    }

    internal static bool TentarMapear(TipoDeNotificacao tipo, out TipoDeEmail tipoDeEmail)
    {
        switch (tipo)
        {
            case TipoDeNotificacao.RetiradaAgendada:
                tipoDeEmail = TipoDeEmail.RetiradaAgendada;
                return true;
            case TipoDeNotificacao.RetiradaReagendada:
                tipoDeEmail = TipoDeEmail.RetiradaReagendada;
                return true;
            case TipoDeNotificacao.RetiradaRecusada:
                tipoDeEmail = TipoDeEmail.RetiradaRecusada;
                return true;
            case TipoDeNotificacao.RetiradaColetada:
                tipoDeEmail = TipoDeEmail.RetiradaColetada;
                return true;
            case TipoDeNotificacao.RetiradaNaoRealizada:
                tipoDeEmail = TipoDeEmail.RetiradaNaoRealizada;
                return true;
            default:
                tipoDeEmail = default;
                return false;
        }
    }
}

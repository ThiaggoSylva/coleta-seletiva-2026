using ColetaSeletiva.Domain.Emails;
using FluentResults;

namespace ColetaSeletiva.Application.Emails;

/// <summary>
/// Mensagem pronta para envio pelo adaptador SMTP (DT-24).
/// </summary>
public sealed record EmailParaEnvio(string Destinatario, string Assunto, string CorpoTexto, string CorpoHtml);

/// <summary>
/// Porta de envio de e-mail. A Application não conhece provedor nem SMTP (DT-24).
/// </summary>
public interface IEnvioDeEmail
{
    Task<Result> EnviarAsync(EmailParaEnvio mensagem, CancellationToken cancellationToken = default);
}

public sealed record PreferenciaDeEmailEntrada(TipoDeEmail Tipo, bool Ativo);

public sealed record PreferenciaDeEmailResposta(TipoDeEmail Tipo, bool Ativo);

public sealed record PreferenciasDeEmailResposta(
    string Email,
    bool EmailConfirmado,
    IReadOnlyList<PreferenciaDeEmailResposta> Preferencias);

/// <summary>
/// Preferências de envio do cidadão e opt-out por link (RF-03; RNF-01).
/// </summary>
public interface IPreferenciasDeEmail
{
    Task<PreferenciasDeEmailResposta> ObterAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task<Result<PreferenciasDeEmailResposta>> AtualizarAsync(
        Guid usuarioId,
        IReadOnlyCollection<PreferenciaDeEmailEntrada> entradas,
        CancellationToken cancellationToken = default);

    Task<Result> DescadastrarAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Confirmação do e-mail do cidadão no cadastro (RF-01).
/// </summary>
public interface IConfirmacaoDeEmail
{
    Task<Result> SolicitarAsync(Guid usuarioId, CancellationToken cancellationToken = default);

    Task<Result> ConfirmarAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Geração e verificação dos tokens opacos usados nos links de e-mail (DT-24).
/// </summary>
public interface ITokensDeEmail
{
    string GerarTokenDeConfirmacao();

    string HashDeConfirmacao(string token);

    string GerarTokenDeDescadastro(Guid usuarioId, TipoDeEmail tipo);

    bool TentarLerDescadastro(string token, out Guid usuarioId, out TipoDeEmail tipo);
}

/// <summary>
/// Configuração pública necessária à Application para montar links e remetente.
/// </summary>
public sealed record OpcoesDeEmail(
    string BaseUrl,
    string Remetente,
    string RemetenteNome,
    TimeSpan ValidadeDaConfirmacao);

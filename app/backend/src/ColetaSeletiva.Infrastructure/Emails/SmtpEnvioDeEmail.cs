using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Application.Erros;
using FluentResults;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Adaptador SMTP (MailKit), configurável por ambiente; em desenvolvimento
/// aponta para o MailHog (DT-24).
/// </summary>
internal sealed class SmtpEnvioDeEmail : IEnvioDeEmail
{
    private readonly OpcoesDeSmtp _opcoes;
    private readonly ILogger<SmtpEnvioDeEmail> _logger;

    public SmtpEnvioDeEmail(OpcoesDeSmtp opcoes, ILogger<SmtpEnvioDeEmail> logger)
    {
        _opcoes = opcoes;
        _logger = logger;
    }

    public async Task<Result> EnviarAsync(
        EmailParaEnvio mensagem,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mensagem);

        if (string.IsNullOrWhiteSpace(_opcoes.Host))
        {
            return Result.Fail(new ErroInterno("O envio de e-mail não está configurado."));
        }

        try
        {
            using var mensagemMime = new MimeMessage();
            mensagemMime.From.Add(new MailboxAddress(_opcoes.RemetenteNome, _opcoes.Remetente));
            mensagemMime.To.Add(MailboxAddress.Parse(mensagem.Destinatario));
            mensagemMime.Subject = mensagem.Assunto;
            mensagemMime.Body = new BodyBuilder
            {
                TextBody = mensagem.CorpoTexto,
                HtmlBody = mensagem.CorpoHtml,
            }.ToMessageBody();

            using var cliente = new SmtpClient
            {
                Timeout = (int)TimeSpan.FromSeconds(_opcoes.TimeoutSegundos).TotalMilliseconds,
            };

            await cliente.ConnectAsync(
                _opcoes.Host,
                _opcoes.Port,
                _opcoes.Seguranca,
                cancellationToken);

            if (!string.IsNullOrWhiteSpace(_opcoes.Usuario))
            {
                await cliente.AuthenticateAsync(_opcoes.Usuario, _opcoes.Senha, cancellationToken);
            }

            await cliente.SendAsync(
                FormatOptions.Default,
                new SmtpSendRequest(mensagemMime),
                cancellationToken);
            await cliente.DisconnectAsync(quit: true, cancellationToken);

            return Result.Ok();
        }
        catch (Exception excecao) when (excecao is not OperationCanceledException)
        {
            _logger.LogWarning(
                "Falha ao enviar e-mail do tipo {Tipo}: {Erro}",
                mensagem.Assunto,
                excecao.GetType().Name);

            return Result.Fail(new ErroInterno("Falha temporária no envio de e-mail."));
        }
    }
}

/// <summary>
/// Configuração do servidor SMTP usada pelo adaptador e pelo worker (DT-24).
/// </summary>
public sealed record OpcoesDeSmtp(
    string Host,
    int Port,
    string Usuario,
    string Senha,
    string Remetente,
    string RemetenteNome,
    SecureSocketOptions Seguranca,
    int TimeoutSegundos);

/// <summary>
/// Configuração do worker de envio: desligável em testes e limitado em lote.
/// </summary>
public sealed record OpcoesDoWorkerDeEmail(
    bool Ativo,
    int IntervaloSegundos,
    int TamanhoDoLote,
    int MaximoDeTentativas);

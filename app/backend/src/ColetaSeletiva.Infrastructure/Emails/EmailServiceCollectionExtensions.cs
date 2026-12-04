using System.Text;
using ColetaSeletiva.Application.Emails;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.Infrastructure.Emails;

public static class EmailServiceCollectionExtensions
{
    /// <summary>
    /// Registra outbox, worker, preferências e confirmação de e-mail (F7; DT-24).
    /// </summary>
    public static IServiceCollection AddEmails(
        this IServiceCollection services,
        IConfiguration configuration,
        string chaveDeAssinatura)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(chaveDeAssinatura);

        var baseUrl = configuracaoDeUrl(configuration);
        var remetente = configuration["Email:Remetente"] ?? "nao-responda@coleta-seletiva.local";
        var remetenteNome = configuration["Email:RemetenteNome"] ?? "Coleta Seletiva";
        var horasDeValidade = LerInteiro(configuration, "Email:ValidadeDaConfirmacaoHoras", 24);

        services.AddSingleton(
            new OpcoesDeEmail(
                baseUrl,
                remetente,
                remetenteNome,
                TimeSpan.FromHours(horasDeValidade)));

        services.AddSingleton(
            new OpcoesDeSmtp(
                configuration["Email:Smtp:Host"] ?? "localhost",
                LerInteiro(configuration, "Email:Smtp:Port", 1025),
                configuration["Email:Smtp:Usuario"] ?? string.Empty,
                configuration["Email:Smtp:Senha"] ?? string.Empty,
                remetente,
                remetenteNome,
                LerSeguranca(configuration["Email:Smtp:Seguranca"]),
                LerInteiro(configuration, "Email:Smtp:TimeoutSegundos", 15)));

        services.AddSingleton(
            new OpcoesDoWorkerDeEmail(
                LerBooleano(configuration, "Email:WorkerAtivo", true),
                LerInteiro(configuration, "Email:IntervaloDoWorkerSegundos", 15),
                LerInteiro(configuration, "Email:TamanhoDoLote", 20),
                LerInteiro(configuration, "Email:MaximoDeTentativas", 5)));

        services.AddSingleton<ITokensDeEmail>(
            new TokensDeEmail(Encoding.UTF8.GetBytes(chaveDeAssinatura)));
        services.AddScoped<IPreferenciasDeEmail, PreferenciasDeEmailService>();
        services.AddScoped<IConfirmacaoDeEmail, ConfirmacaoDeEmailService>();
        services.AddScoped<EmailsDeEventoService>();
        services.AddScoped<IEnvioDeEmail, SmtpEnvioDeEmail>();
        services.AddHostedService<EnvioDeEmailsWorker>();

        return services;

        static string configuracaoDeUrl(IConfiguration configuracao)
        {
            var url = configuracao["Email:BaseUrl"];
            if (string.IsNullOrWhiteSpace(url))
            {
                url = configuracao["Sessao:OrigemPermitida"];
            }

            return string.IsNullOrWhiteSpace(url) ? "http://localhost:4200" : url.TrimEnd('/');
        }
    }

    private static int LerInteiro(IConfiguration configuration, string chave, int padrao) =>
        int.TryParse(configuration[chave], out var valor) && valor > 0 ? valor : padrao;

    private static bool LerBooleano(IConfiguration configuration, string chave, bool padrao) =>
        bool.TryParse(configuration[chave], out var valor) ? valor : padrao;

    private static SecureSocketOptions LerSeguranca(string? valor) =>
        Enum.TryParse<SecureSocketOptions>(valor, ignoreCase: true, out var opcao)
            ? opcao
            : SecureSocketOptions.None;
}

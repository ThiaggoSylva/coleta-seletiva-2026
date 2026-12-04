using ColetaSeletiva.Infrastructure.Emails;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Infrastructure;

/// <summary>
/// Registra o stack de e-mails (F7) nos provedores de teste montados manualmente.
/// Os testes de integração não precisam de SMTP: as mensagens ficam na outbox do banco.
/// </summary>
internal static class EmailsDeTeste
{
    public const string ChaveDeAssinatura = "chave-de-testes-com-pelo-menos-32-bytes!!";

    public static IServiceCollection AdicionarEmailsParaTestes(this IServiceCollection servicos)
    {
        ArgumentNullException.ThrowIfNull(servicos);

        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["Email:BaseUrl"] = "http://localhost:4200",
                ["Email:WorkerAtivo"] = "false",
                ["Email:Smtp:Host"] = "127.0.0.1",
                ["Email:Smtp:Port"] = "1025",
            })
            .Build();

        return servicos.AddEmails(configuracao, ChaveDeAssinatura);
    }
}

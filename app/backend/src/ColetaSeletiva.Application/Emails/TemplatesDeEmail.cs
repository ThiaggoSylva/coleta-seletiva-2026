using ColetaSeletiva.Domain.Emails;

namespace ColetaSeletiva.Application.Emails;

/// <summary>
/// Templates mínimos dos e-mails, sem endereço completo nem telefone (RNF-01).
/// </summary>
public static class TemplatesDeEmail
{
    public static (string Assunto, string Texto, string Html) Confirmacao(
        string nome,
        string link,
        TimeSpan validade)
    {
        var horas = Math.Max(1, (int)Math.Round(validade.TotalHours));
        var assunto = "Confirme seu e-mail na Coleta Seletiva";
        var texto =
            $"Olá, {nome}.\n\n"
            + "Confirme seu e-mail para receber avisos das suas solicitações de retirada:\n"
            + $"{link}\n\n"
            + $"O link expira em {horas} hora(s). Se você não criou a conta, ignore esta mensagem.\n";

        var html =
            $"<p>Olá, {Escapar(nome)}.</p>"
            + "<p>Confirme seu e-mail para receber avisos das suas solicitações de retirada.</p>"
            + $"<p><a href=\"{Escapar(link)}\">Confirmar e-mail</a></p>"
            + $"<p>O link expira em {horas} hora(s). Se você não criou a conta, ignore esta mensagem.</p>";

        return (assunto, texto, html);
    }

    public static (string Assunto, string Texto, string Html) EventoDeRetirada(
        TipoDeEmail tipo,
        string titulo,
        string mensagem,
        string linkDeDescadastro)
    {
        var assunto = tipo switch
        {
            TipoDeEmail.RetiradaAgendada => "Sua retirada foi agendada",
            TipoDeEmail.RetiradaReagendada => "Sua retirada foi reagendada",
            TipoDeEmail.RetiradaRecusada => "Sua solicitação de retirada foi recusada",
            TipoDeEmail.RetiradaColetada => "Sua retirada foi coletada",
            TipoDeEmail.RetiradaNaoRealizada => "Sua retirada não foi realizada",
            _ => titulo,
        };

        var texto =
            $"{titulo}\n\n"
            + $"{mensagem}\n\n"
            + "Você recebe este aviso porque ativou os e-mails de retirada.\n"
            + $"Para não receber mais estes avisos: {linkDeDescadastro}\n";

        var html =
            $"<p><strong>{Escapar(titulo)}</strong></p>"
            + $"<p>{Escapar(mensagem)}</p>"
            + "<p>Você recebe este aviso porque ativou os e-mails de retirada.</p>"
            + $"<p><a href=\"{Escapar(linkDeDescadastro)}\">Não quero mais receber estes avisos</a></p>";

        return (assunto, texto, html);
    }

    public static string Escapar(string valor) =>
        valor
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal);
}

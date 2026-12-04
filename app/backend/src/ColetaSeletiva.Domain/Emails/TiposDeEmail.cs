namespace ColetaSeletiva.Domain.Emails;

/// <summary>
/// Assunto de um e-mail transacional (RF-01, RF-02).
/// </summary>
public enum TipoDeEmail
{
    ConfirmacaoDeEmail,
    RetiradaAgendada,
    RetiradaReagendada,
    RetiradaRecusada,
    RetiradaColetada,
    RetiradaNaoRealizada,
}

/// <summary>
/// Estado de envio de uma mensagem da outbox (DT-24).
/// </summary>
public enum EstadoDaMensagem
{
    Pendente,
    Enviada,
    Erro,
}

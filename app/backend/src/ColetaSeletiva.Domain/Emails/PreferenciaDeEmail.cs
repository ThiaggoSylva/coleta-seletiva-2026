namespace ColetaSeletiva.Domain.Emails;

/// <summary>
/// Preferência de recebimento por tipo de evento (RF-03; RNF-01).
/// </summary>
public sealed class PreferenciaDeEmail
{
    private PreferenciaDeEmail()
    {
    }

    private PreferenciaDeEmail(
        Guid id,
        Guid usuarioId,
        TipoDeEmail tipo,
        bool ativo,
        DateTimeOffset atualizadaEmUtc)
    {
        Id = id;
        UsuarioId = usuarioId;
        Tipo = tipo;
        Ativo = ativo;
        AtualizadaEmUtc = atualizadaEmUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid UsuarioId { get; private set; }

    public TipoDeEmail Tipo { get; private set; }

    public bool Ativo { get; private set; }

    public DateTimeOffset AtualizadaEmUtc { get; private set; }

    public static PreferenciaDeEmail Criar(
        Guid usuarioId,
        TipoDeEmail tipo,
        bool ativo,
        DateTimeOffset atualizadaEmUtc)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O cidadão é obrigatório.", nameof(usuarioId));
        }

        if (!EhEventoDeRetirada(tipo))
        {
            throw new ArgumentOutOfRangeException(
                nameof(tipo),
                tipo,
                "Somente eventos de retirada possuem preferência de envio.");
        }

        return new PreferenciaDeEmail(Guid.NewGuid(), usuarioId, tipo, ativo, atualizadaEmUtc);
    }

    public void Definir(bool ativo, DateTimeOffset atualizadaEmUtc)
    {
        Ativo = ativo;
        AtualizadaEmUtc = atualizadaEmUtc.ToUniversalTime();
    }

    public static bool EhEventoDeRetirada(TipoDeEmail tipo) =>
        tipo is TipoDeEmail.RetiradaAgendada
            or TipoDeEmail.RetiradaReagendada
            or TipoDeEmail.RetiradaRecusada
            or TipoDeEmail.RetiradaColetada
            or TipoDeEmail.RetiradaNaoRealizada;
}

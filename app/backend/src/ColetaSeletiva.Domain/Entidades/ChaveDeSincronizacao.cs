namespace ColetaSeletiva.Domain.Entidades;

/// <summary>
/// Registro de uma execução offline já aplicada, identificada pela chave gerada
/// no dispositivo. O índice único por organização garante idempotência (RN-07; DT-29).
/// </summary>
public sealed class ChaveDeSincronizacao : IEntidadeDaOrganizacao
{
    private ChaveDeSincronizacao()
    {
    }

    private ChaveDeSincronizacao(
        Guid id,
        Guid organizacaoId,
        Guid chave,
        Guid solicitacaoDeRetiradaId,
        Guid rotaId,
        Guid coletorUsuarioId,
        DateTimeOffset aplicadaEmUtc)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        Chave = chave;
        SolicitacaoDeRetiradaId = solicitacaoDeRetiradaId;
        RotaId = rotaId;
        ColetorUsuarioId = coletorUsuarioId;
        AplicadaEmUtc = aplicadaEmUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid Chave { get; private set; }

    public Guid SolicitacaoDeRetiradaId { get; private set; }

    public Guid RotaId { get; private set; }

    public Guid ColetorUsuarioId { get; private set; }

    public DateTimeOffset AplicadaEmUtc { get; private set; }

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(
                nameof(value),
                "A organização da chave de sincronização é obrigatória.");
    }

    public static ChaveDeSincronizacao Criar(
        Guid organizacaoId,
        Guid chave,
        Guid solicitacaoDeRetiradaId,
        Guid rotaId,
        Guid coletorUsuarioId,
        DateTimeOffset agora)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A organização da chave é obrigatória.",
                nameof(organizacaoId));
        }

        if (chave == Guid.Empty)
        {
            throw new ArgumentException("A chave de sincronização é obrigatória.", nameof(chave));
        }

        return new ChaveDeSincronizacao(
            Guid.NewGuid(),
            organizacaoId,
            chave,
            solicitacaoDeRetiradaId,
            rotaId,
            coletorUsuarioId,
            agora);
    }
}

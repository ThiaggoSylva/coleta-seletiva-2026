namespace ColetaSeletiva.Domain.Entidades;

/// <summary>
/// Estados da rota de coleta (RF-13; DT-28).
/// </summary>
public enum EstadoDaRota
{
    Planejada,
    EmAndamento,
    Concluida,
    Cancelada,
}

/// <summary>
/// Origem da ordem dos itens da rota (RF-12; RN-05).
/// </summary>
public enum OrigemDaOrdem
{
    Sugerida,
    Manual,
}

/// <summary>
/// Rota de coleta de uma organização, data e período, com itens ordenados (RF-12–RF-13; DT-28).
/// </summary>
public sealed class Rota : IEntidadeDaOrganizacao
{
    private Rota()
    {
    }

    private Rota(
        Guid id,
        Guid organizacaoId,
        DateOnly dataLocal,
        PeriodoDeRetirada periodo,
        DateTimeOffset agora)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        DataLocal = dataLocal;
        Periodo = periodo;
        Estado = EstadoDaRota.Planejada;
        CriadoEmUtc = agora.ToUniversalTime();
        AtualizadoEmUtc = CriadoEmUtc;
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public DateOnly DataLocal { get; private set; }

    public PeriodoDeRetirada Periodo { get; private set; }

    public Guid? ColetorUsuarioId { get; private set; }

    public EstadoDaRota Estado { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public DateTimeOffset AtualizadoEmUtc { get; private set; }

    public DateTimeOffset? IniciadaEmUtc { get; private set; }

    public DateTimeOffset? ConcluidaEmUtc { get; private set; }

    public DateTimeOffset? CanceladaEmUtc { get; private set; }

    public byte[] Versao { get; private set; } = [];

    public List<RotaItem> Itens { get; private set; } = [];

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(nameof(value), "A organização da rota é obrigatória.");
    }

    public bool EstaAtiva => Estado is EstadoDaRota.Planejada or EstadoDaRota.EmAndamento;

    public static Rota Criar(
        Guid organizacaoId,
        DateOnly dataLocal,
        PeriodoDeRetirada periodo,
        DateTimeOffset agora)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException("A organização da rota é obrigatória.", nameof(organizacaoId));
        }

        if (!Enum.IsDefined(periodo))
        {
            throw new ArgumentOutOfRangeException(nameof(periodo), periodo, "Período inválido.");
        }

        return new Rota(Guid.NewGuid(), organizacaoId, dataLocal, periodo, agora);
    }

    public RotaItem AdicionarItem(
        Guid solicitacaoDeRetiradaId,
        OrigemDaOrdem origemDaOrdem,
        DateTimeOffset agora)
    {
        ExigirAtiva("alterar itens");

        if (solicitacaoDeRetiradaId == Guid.Empty)
        {
            throw new ArgumentException(
                "A retirada do item é obrigatória.",
                nameof(solicitacaoDeRetiradaId));
        }

        if (!Enum.IsDefined(origemDaOrdem))
        {
            throw new ArgumentOutOfRangeException(
                nameof(origemDaOrdem),
                origemDaOrdem,
                "Origem da ordem inválida.");
        }

        if (Itens.Any(item => item.SolicitacaoDeRetiradaId == solicitacaoDeRetiradaId))
        {
            throw new InvalidOperationException("A retirada já pertence a esta rota.");
        }

        var proximaOrdem = Itens.Count == 0 ? 1 : Itens.Max(item => item.Ordem) + 1;
        var novoItem = RotaItem.Criar(solicitacaoDeRetiradaId, proximaOrdem, origemDaOrdem);
        Itens.Add(novoItem);
        Atualizar(agora);

        return novoItem;
    }

    public void Iniciar(DateTimeOffset agora)
    {
        ExigirEstado(EstadoDaRota.Planejada, "iniciar");

        Estado = EstadoDaRota.EmAndamento;
        IniciadaEmUtc = agora.ToUniversalTime();
        Atualizar(agora);
    }

    public void Concluir(DateTimeOffset agora)
    {
        ExigirEstado(EstadoDaRota.EmAndamento, "concluir");

        Estado = EstadoDaRota.Concluida;
        ConcluidaEmUtc = agora.ToUniversalTime();
        DesativarItens();
        Atualizar(agora);
    }

    public void Cancelar(DateTimeOffset agora)
    {
        if (!EstaAtiva)
        {
            throw new InvalidOperationException(
                $"Não é possível cancelar uma rota no estado {Estado}.");
        }

        Estado = EstadoDaRota.Cancelada;
        CanceladaEmUtc = agora.ToUniversalTime();
        DesativarItens();
        Atualizar(agora);
    }

    private void ExigirAtiva(string operacao)
    {
        if (!EstaAtiva)
        {
            throw new InvalidOperationException(
                $"Não é possível {operacao} de uma rota no estado {Estado}.");
        }
    }

    private void ExigirEstado(EstadoDaRota esperado, string operacao)
    {
        if (Estado != esperado)
        {
            throw new InvalidOperationException(
                $"Não é possível {operacao} uma rota no estado {Estado}.");
        }
    }

    private void DesativarItens()
    {
        foreach (var item in Itens)
        {
            item.Desativar();
        }
    }

    private void Atualizar(DateTimeOffset agora)
    {
        AtualizadoEmUtc = agora.ToUniversalTime();
    }
}

/// <summary>
/// Retirada que compõe uma rota, com ordem e origem da ordem (RF-12; RN-06; DT-28).
/// </summary>
public sealed class RotaItem
{
    private RotaItem()
    {
    }

    private RotaItem(
        Guid id,
        Guid rotaId,
        Guid solicitacaoDeRetiradaId,
        int ordem,
        OrigemDaOrdem origemDaOrdem)
    {
        Id = id;
        RotaId = rotaId;
        SolicitacaoDeRetiradaId = solicitacaoDeRetiradaId;
        Ordem = ordem;
        OrigemDaOrdem = origemDaOrdem;
        Ativa = true;
    }

    public Guid Id { get; private set; }

    public Guid RotaId { get; private set; }

    public Guid SolicitacaoDeRetiradaId { get; private set; }

    public int Ordem { get; private set; }

    public OrigemDaOrdem OrigemDaOrdem { get; private set; }

    /// <summary>
    /// Indica que a retirada pertence a uma rota ativa; sustenta o índice único
    /// filtrado de rota ativa por retirada (RN-06).
    /// </summary>
    public bool Ativa { get; private set; }

    internal static RotaItem Criar(
        Guid solicitacaoDeRetiradaId,
        int ordem,
        OrigemDaOrdem origemDaOrdem)
    {
        if (ordem <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ordem), ordem, "A ordem deve ser positiva.");
        }

        return new RotaItem(
            Guid.NewGuid(),
            Guid.Empty,
            solicitacaoDeRetiradaId,
            ordem,
            origemDaOrdem);
    }

    internal void Desativar()
    {
        Ativa = false;
    }
}

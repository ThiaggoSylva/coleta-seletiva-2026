using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Tests.Entidades;

[TestClass]
public sealed class RotaTests
{
    private static readonly Guid OrganizacaoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Agora = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Criacao_guarda_organizacao_data_periodo_e_estado_planejada()
    {
        var rota = Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Manha,
            Agora);

        Assert.AreEqual(OrganizacaoId, rota.OrganizacaoId);
        Assert.AreEqual(new DateOnly(2026, 12, 10), rota.DataLocal);
        Assert.AreEqual(PeriodoDeRetirada.Manha, rota.Periodo);
        Assert.AreEqual(EstadoDaRota.Planejada, rota.Estado);
        Assert.AreEqual(Agora, rota.CriadoEmUtc);
        Assert.AreEqual(Agora, rota.AtualizadoEmUtc);
        Assert.IsTrue(rota.EstaAtiva);
        Assert.IsNull(rota.ColetorUsuarioId);
        Assert.AreEqual(0, rota.Itens.Count);
    }

    [TestMethod]
    public void Criacao_exige_organizacao_e_periodo_valido()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => Rota.Criar(
                Guid.Empty,
                new DateOnly(2026, 12, 10),
                PeriodoDeRetirada.Manha,
                Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => Rota.Criar(
                OrganizacaoId,
                new DateOnly(2026, 12, 10),
                (PeriodoDeRetirada)9,
                Agora));
    }

    [TestMethod]
    public void Adicionar_item_atribui_ordem_sequencial_e_origem()
    {
        var rota = CriarRota();
        var primeira = Guid.NewGuid();
        var segunda = Guid.NewGuid();

        var item1 = rota.AdicionarItem(primeira, OrigemDaOrdem.Sugerida, Agora);
        var item2 = rota.AdicionarItem(segunda, OrigemDaOrdem.Sugerida, Agora);

        Assert.AreEqual(1, item1.Ordem);
        Assert.AreEqual(2, item2.Ordem);
        Assert.AreEqual(OrigemDaOrdem.Sugerida, item1.OrigemDaOrdem);
        Assert.AreEqual(primeira, item1.SolicitacaoDeRetiradaId);
        Assert.IsTrue(item1.Ativa);
        Assert.IsTrue(item2.Ativa);
        Assert.AreEqual(2, rota.Itens.Count);
    }

    [TestMethod]
    public void Adicionar_item_recusa_retirada_repetida_ou_identificador_vazio()
    {
        var rota = CriarRota();
        var solicitacaoId = Guid.NewGuid();
        rota.AdicionarItem(solicitacaoId, OrigemDaOrdem.Sugerida, Agora);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.AdicionarItem(solicitacaoId, OrigemDaOrdem.Manual, Agora));
        Assert.ThrowsExactly<ArgumentException>(
            () => rota.AdicionarItem(Guid.Empty, OrigemDaOrdem.Manual, Agora));
        Assert.IsFalse(rota.Itens.Any(item => item.SolicitacaoDeRetiradaId == Guid.Empty));
    }

    [TestMethod]
    public void Iniciar_transita_de_planejada_para_em_andamento()
    {
        var rota = CriarRota();
        var inicio = Agora.AddHours(1);

        rota.Iniciar(inicio);

        Assert.AreEqual(EstadoDaRota.EmAndamento, rota.Estado);
        Assert.AreEqual(inicio, rota.IniciadaEmUtc);
        Assert.AreEqual(inicio, rota.AtualizadoEmUtc);
        Assert.IsTrue(rota.EstaAtiva);
    }

    [TestMethod]
    public void Iniciar_recusa_rota_que_nao_esta_planejada()
    {
        var rota = CriarRota();
        rota.Iniciar(Agora);
        rota.Concluir(Agora.AddHours(2));

        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.Iniciar(Agora.AddHours(3)));
        Assert.AreEqual(EstadoDaRota.Concluida, rota.Estado);
    }

    [TestMethod]
    public void Concluir_transita_de_em_andamento_e_desativa_itens()
    {
        var rota = CriarRota();
        var item = rota.AdicionarItem(Guid.NewGuid(), OrigemDaOrdem.Sugerida, Agora);
        rota.Iniciar(Agora.AddHours(1));
        var conclusao = Agora.AddHours(2);

        rota.Concluir(conclusao);

        Assert.AreEqual(EstadoDaRota.Concluida, rota.Estado);
        Assert.AreEqual(conclusao, rota.ConcluidaEmUtc);
        Assert.IsFalse(rota.EstaAtiva);
        Assert.IsFalse(item.Ativa);
    }

    [TestMethod]
    public void Concluir_recusa_rota_planejada_ou_cancelada()
    {
        var planejada = CriarRota();
        Assert.ThrowsExactly<InvalidOperationException>(
            () => planejada.Concluir(Agora));
        Assert.AreEqual(EstadoDaRota.Planejada, planejada.Estado);

        var cancelada = CriarRota();
        cancelada.Cancelar(Agora);
        Assert.ThrowsExactly<InvalidOperationException>(
            () => cancelada.Concluir(Agora.AddHours(1)));
        Assert.AreEqual(EstadoDaRota.Cancelada, cancelada.Estado);
    }

    [TestMethod]
    public void Cancelar_e_permitido_em_planejada_e_em_andamento()
    {
        var planejada = CriarRota();
        var itemPlanejada = planejada.AdicionarItem(Guid.NewGuid(), OrigemDaOrdem.Sugerida, Agora);
        planejada.Cancelar(Agora.AddMinutes(30));

        Assert.AreEqual(EstadoDaRota.Cancelada, planejada.Estado);
        Assert.AreEqual(Agora.AddMinutes(30), planejada.CanceladaEmUtc);
        Assert.IsFalse(itemPlanejada.Ativa);

        var emAndamento = CriarRota();
        var itemEmAndamento = emAndamento.AdicionarItem(
            Guid.NewGuid(),
            OrigemDaOrdem.Manual,
            Agora);
        emAndamento.Iniciar(Agora.AddHours(1));
        emAndamento.Cancelar(Agora.AddHours(2));

        Assert.AreEqual(EstadoDaRota.Cancelada, emAndamento.Estado);
        Assert.IsFalse(itemEmAndamento.Ativa);
    }

    [TestMethod]
    public void Cancelar_recusa_rota_ja_encerrada()
    {
        var concluida = CriarRota();
        concluida.Iniciar(Agora);
        concluida.Concluir(Agora.AddHours(1));
        Assert.ThrowsExactly<InvalidOperationException>(
            () => concluida.Cancelar(Agora.AddHours(2)));
        Assert.AreEqual(EstadoDaRota.Concluida, concluida.Estado);

        var cancelada = CriarRota();
        cancelada.Cancelar(Agora);
        Assert.ThrowsExactly<InvalidOperationException>(
            () => cancelada.Cancelar(Agora.AddHours(1)));
        Assert.AreEqual(EstadoDaRota.Cancelada, cancelada.Estado);
    }

    [TestMethod]
    public void Adicionar_item_recusa_rota_encerrada()
    {
        var rota = CriarRota();
        rota.Cancelar(Agora);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.AdicionarItem(Guid.NewGuid(), OrigemDaOrdem.Sugerida, Agora));
        Assert.AreEqual(0, rota.Itens.Count);
    }

    [TestMethod]
    public void Rota_cancelada_nao_pertence_ao_escopo_de_rotas_ativas()
    {
        var rota = CriarRota();

        Assert.IsTrue(rota.EstaAtiva);
        rota.Cancelar(Agora);
        Assert.IsFalse(rota.EstaAtiva);
    }

    private static Rota CriarRota()
    {
        return Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Tarde,
            Agora);
    }
}

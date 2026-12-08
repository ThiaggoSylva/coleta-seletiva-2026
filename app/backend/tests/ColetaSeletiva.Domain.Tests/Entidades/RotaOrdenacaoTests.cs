using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Tests.Entidades;

/// <summary>
/// Reordenação manual e atribuição de coletor preservando as transições
/// fechadas da rota (RF-12; RF-13; DT-28).
/// </summary>
[TestClass]
public sealed class RotaOrdenacaoTests
{
    private static readonly Guid OrganizacaoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Agora = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Reordenacao_manual_troca_a_ordem_e_registra_a_origem()
    {
        var rota = Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Manha,
            Agora);
        var primeira = Guid.NewGuid();
        var segunda = Guid.NewGuid();
        rota.AdicionarItem(primeira, OrigemDaOrdem.Sugerida, Agora);
        rota.AdicionarItem(segunda, OrigemDaOrdem.Sugerida, Agora);

        rota.DefinirOrdem(
            [(primeira, 2), (segunda, 1)],
            OrigemDaOrdem.Manual,
            Agora.AddMinutes(5));

        Assert.AreEqual(2, rota.Itens.Single(item => item.SolicitacaoDeRetiradaId == primeira).Ordem);
        Assert.AreEqual(1, rota.Itens.Single(item => item.SolicitacaoDeRetiradaId == segunda).Ordem);
        Assert.IsTrue(
            rota.Itens.All(item => item.OrigemDaOrdem == OrigemDaOrdem.Manual));
        Assert.AreEqual(Agora.AddMinutes(5), rota.AtualizadoEmUtc);
    }

    [TestMethod]
    public void Reordenacao_recusa_conjunto_incompleto_ou_ordem_repetida()
    {
        var rota = Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Manha,
            Agora);
        var primeira = Guid.NewGuid();
        var segunda = Guid.NewGuid();
        rota.AdicionarItem(primeira, OrigemDaOrdem.Sugerida, Agora);
        rota.AdicionarItem(segunda, OrigemDaOrdem.Sugerida, Agora);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.DefinirOrdem(
                [(primeira, 1)],
                OrigemDaOrdem.Manual,
                Agora));
        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.DefinirOrdem(
                [(primeira, 1), (segunda, 1)],
                OrigemDaOrdem.Manual,
                Agora));
    }

    [TestMethod]
    public void Preparar_reordenacao_afasta_as_ordens_para_evitar_conflito_no_indice()
    {
        var rota = Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Manha,
            Agora);
        var primeira = Guid.NewGuid();
        var segunda = Guid.NewGuid();
        rota.AdicionarItem(primeira, OrigemDaOrdem.Sugerida, Agora);
        rota.AdicionarItem(segunda, OrigemDaOrdem.Sugerida, Agora);

        var ordensOriginais = rota.Itens.Select(item => item.Ordem).ToHashSet();

        rota.PrepararReordenacao(Agora.AddMinutes(3));

        var afastadas = rota.Itens.Select(item => item.Ordem).ToHashSet();
        Assert.IsTrue(
            afastadas.All(ordem => ordem > ordensOriginais.Max()),
            "As ordens afastadas não podem colidir com as atuais.");
        Assert.AreEqual(2, afastadas.Count, "O afastamento deve manter as ordens únicas.");

        rota.DefinirOrdem(
            [(primeira, 2), (segunda, 1)],
            OrigemDaOrdem.Manual,
            Agora.AddMinutes(4));

        Assert.AreEqual(2, rota.Itens.Single(item => item.SolicitacaoDeRetiradaId == primeira).Ordem);
        Assert.AreEqual(1, rota.Itens.Single(item => item.SolicitacaoDeRetiradaId == segunda).Ordem);
    }

    [TestMethod]
    public void Atribuir_coletor_exige_rota_ativa_e_coletor()
    {
        var rota = Rota.Criar(
            OrganizacaoId,
            new DateOnly(2026, 12, 10),
            PeriodoDeRetirada.Manha,
            Agora);
        var coletor = Guid.NewGuid();

        rota.AtribuirColetor(coletor, Agora);
        Assert.AreEqual(coletor, rota.ColetorUsuarioId);

        Assert.ThrowsExactly<ArgumentException>(
            () => rota.AtribuirColetor(Guid.Empty, Agora));

        rota.Cancelar(Agora);
        Assert.ThrowsExactly<InvalidOperationException>(
            () => rota.AtribuirColetor(Guid.NewGuid(), Agora));
    }
}

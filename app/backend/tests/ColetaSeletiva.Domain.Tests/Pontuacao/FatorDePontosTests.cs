using ColetaSeletiva.Domain.Pontuacao;

namespace ColetaSeletiva.Domain.Tests.Pontuacao;

[TestClass]
public sealed class FatorDePontosTests
{
    private static readonly Guid OrganizacaoId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid TipoResiduoId = Guid.Parse("77777777-7777-7777-7777-777777777777");
    private static readonly DateTimeOffset Agora = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Fator_vale_entre_o_inicio_e_o_fim_da_vigencia()
    {
        var fator = FatorDePontos.Criar(
            OrganizacaoId,
            TipoResiduoId,
            2m,
            new DateOnly(2026, 12, 1),
            new DateOnly(2026, 12, 31),
            Agora);

        Assert.IsFalse(fator.VigenteEm(new DateOnly(2026, 11, 30)));
        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 12, 1)));
        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 12, 31)));
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2027, 1, 1)));
    }

    [TestMethod]
    public void Fator_sem_fim_permanece_vigente()
    {
        var fator = FatorDePontos.Criar(
            OrganizacaoId,
            TipoResiduoId,
            5m,
            new DateOnly(2026, 12, 1),
            null,
            Agora);

        Assert.IsTrue(fator.VigenteEm(new DateOnly(2030, 1, 1)));
    }

    [TestMethod]
    public void Fator_rejeita_organizacao_tipo_e_valor_invalidos()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => FatorDePontos.Criar(
                Guid.Empty, TipoResiduoId, 2m, new DateOnly(2026, 12, 1), null, Agora));
        Assert.ThrowsExactly<ArgumentException>(
            () => FatorDePontos.Criar(
                OrganizacaoId, Guid.Empty, 2m, new DateOnly(2026, 12, 1), null, Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => FatorDePontos.Criar(
                OrganizacaoId, TipoResiduoId, 0m, new DateOnly(2026, 12, 1), null, Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => FatorDePontos.Criar(
                OrganizacaoId, TipoResiduoId, 1.0001m, new DateOnly(2026, 12, 1), null, Agora));
        Assert.ThrowsExactly<ArgumentException>(
            () => FatorDePontos.Criar(
                OrganizacaoId,
                TipoResiduoId,
                2m,
                new DateOnly(2026, 12, 10),
                new DateOnly(2026, 12, 1),
                Agora));
    }

    [TestMethod]
    public void Faixa_de_nivel_exige_nome_e_pontos_nao_negativos()
    {
        var faixa = FaixaNivel.Criar("  Inicial  ", 0, 0, Agora);

        Assert.AreEqual("Inicial", faixa.Nome);
        Assert.AreEqual(0, faixa.PontosMinimos);
        Assert.AreEqual(0, faixa.Ordem);

        Assert.ThrowsExactly<ArgumentException>(() => FaixaNivel.Criar("   ", 10, 1, Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => FaixaNivel.Criar("Bronze", -1, 1, Agora));
    }
}

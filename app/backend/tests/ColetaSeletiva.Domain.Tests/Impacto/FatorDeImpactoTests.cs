using ColetaSeletiva.Domain.Impacto;

namespace ColetaSeletiva.Domain.Tests.Impacto;

[TestClass]
public sealed class FatorDeImpactoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Criar_normaliza_unidade_e_fonte_e_calcula_vigencia()
    {
        var fator = FatorDeImpacto.Criar(
            Guid.NewGuid(),
            1.5m,
            " kgCO2e/kg ",
            " Fonte oficial ",
            1,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 12, 31),
            Agora);

        Assert.AreEqual("kgCO2e/kg", fator.Unidade);
        Assert.AreEqual("Fonte oficial", fator.Fonte);
        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 6, 1)));
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2027, 1, 1)));
    }

    [TestMethod]
    public void Criar_recusa_valor_nao_positivo_e_casas_demais()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            FatorDeImpacto.Criar(
                Guid.NewGuid(),
                0m,
                "kgCO2e/kg",
                "Fonte",
                1,
                new DateOnly(2026, 1, 1),
                null,
                Agora));

        Assert.ThrowsExactly<ArgumentException>(() =>
            FatorDeImpacto.Criar(
                Guid.NewGuid(),
                1.1234567m,
                "kgCO2e/kg",
                "Fonte",
                1,
                new DateOnly(2026, 1, 1),
                null,
                Agora));
    }

    [TestMethod]
    public void Criar_recusa_fim_antes_do_inicio()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            FatorDeImpacto.Criar(
                Guid.NewGuid(),
                1m,
                "kgCO2e/kg",
                "Fonte",
                1,
                new DateOnly(2026, 6, 1),
                new DateOnly(2026, 5, 31),
                Agora));
    }

    [TestMethod]
    public void Encerrar_limita_a_vigencia_sem_mudar_o_valor()
    {
        var fator = FatorDeImpacto.Criar(
            Guid.NewGuid(),
            1.5m,
            "kgCO2e/kg",
            "Fonte",
            1,
            new DateOnly(2026, 1, 1),
            null,
            Agora);

        fator.Encerrar(new DateOnly(2026, 8, 31));

        Assert.AreEqual(1.5m, fator.Valor);
        Assert.AreEqual(new DateOnly(2026, 8, 31), fator.VigenteAte);
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2026, 9, 1)));
    }
}

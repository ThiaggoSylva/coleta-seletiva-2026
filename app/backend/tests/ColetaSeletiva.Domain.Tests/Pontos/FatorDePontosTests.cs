using ColetaSeletiva.Domain.Pontos;

namespace ColetaSeletiva.Domain.Tests.Pontos;

[TestClass]
public sealed class FatorDePontosTests
{
    private static readonly DateTimeOffset Agora =
        new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Fator_vigente_considera_inicio_e_fim()
    {
        var fator = FatorDePontos.Criar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2m,
            new DateOnly(2026, 1, 1),
            new DateOnly(2026, 6, 30),
            Agora);

        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 1, 1)));
        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 6, 30)));
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2025, 12, 31)));
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2026, 7, 1)));
    }

    [TestMethod]
    public void Fator_aberto_continua_vigente()
    {
        var fator = FatorDePontos.Criar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            1.5m,
            new DateOnly(2026, 1, 1),
            null,
            Agora);

        Assert.IsTrue(fator.VigenteEm(new DateOnly(2030, 12, 31)));
    }

    [TestMethod]
    public void Fator_negativo_e_recusado()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => FatorDePontos.Criar(
                Guid.NewGuid(),
                Guid.NewGuid(),
                -1m,
                new DateOnly(2026, 1, 1),
                null,
                Agora));
    }

    [TestMethod]
    public void Encerrar_mantem_o_fator_e_limita_a_vigencia()
    {
        var fator = FatorDePontos.Criar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2m,
            new DateOnly(2026, 1, 1),
            null,
            Agora);

        fator.Encerrar(new DateOnly(2026, 5, 31));

        Assert.AreEqual(2m, fator.Fator);
        Assert.AreEqual(new DateOnly(2026, 5, 31), fator.VigenteAte);
        Assert.IsTrue(fator.VigenteEm(new DateOnly(2026, 5, 31)));
        Assert.IsFalse(fator.VigenteEm(new DateOnly(2026, 6, 1)));
    }

    [TestMethod]
    public void Encerrar_antes_do_inicio_e_recusado()
    {
        var fator = FatorDePontos.Criar(
            Guid.NewGuid(),
            Guid.NewGuid(),
            2m,
            new DateOnly(2026, 1, 1),
            null,
            Agora);

        Assert.ThrowsExactly<ArgumentException>(
            () => fator.Encerrar(new DateOnly(2025, 12, 31)));
    }

    [TestMethod]
    public void Fim_anterior_ao_inicio_e_recusado()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => FatorDePontos.Criar(
                Guid.NewGuid(),
                Guid.NewGuid(),
                1m,
                new DateOnly(2026, 2, 1),
                new DateOnly(2026, 1, 1),
                Agora));
    }
}

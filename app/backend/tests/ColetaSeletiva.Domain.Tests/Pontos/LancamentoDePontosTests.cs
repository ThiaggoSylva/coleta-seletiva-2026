using ColetaSeletiva.Domain.Pontos;

namespace ColetaSeletiva.Domain.Tests.Pontos;

[TestClass]
public sealed class LancamentoDePontosTests
{
    private static readonly DateTimeOffset Agora =
        new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Credito_copia_o_fator_e_calcula_os_pontos()
    {
        var cidadaoId = Guid.NewGuid();
        var organizacaoId = Guid.NewGuid();
        var volumeId = Guid.NewGuid();

        var lancamento = LancamentoDePontos.CriarCredito(
            cidadaoId,
            organizacaoId,
            volumeId,
            4.250m,
            2m,
            Agora);

        Assert.AreEqual(TipoLancamentoDePontos.Credito, lancamento.Tipo);
        Assert.AreEqual(8, lancamento.Pontos);
        Assert.AreEqual(2m, lancamento.Fator);
        Assert.AreEqual(volumeId, lancamento.RegistroVolumeId);
        Assert.AreEqual(cidadaoId, lancamento.CidadaoId);
    }

    [TestMethod]
    public void Correcao_pode_ser_negativa_e_exige_motivo()
    {
        var correcao = LancamentoDePontos.CriarCorrecao(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            -2,
            2m,
            Agora,
            "Ajuste de volume");

        Assert.AreEqual(TipoLancamentoDePontos.Correcao, correcao.Tipo);
        Assert.AreEqual(-2, correcao.Pontos);

        Assert.ThrowsExactly<ArgumentException>(
            () => LancamentoDePontos.CriarCorrecao(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                -2,
                2m,
                Agora,
                " "));
    }

    [TestMethod]
    public void Pendencia_exige_pontos_positivos()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoDePontos.CriarPendencia(
                Guid.NewGuid(),
                Guid.NewGuid(),
                Guid.NewGuid(),
                0,
                2m,
                Agora,
                "Excedente"));
    }

    [TestMethod]
    public void Credito_sem_cidadao_e_recusado()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => LancamentoDePontos.CriarCredito(
                Guid.Empty,
                Guid.NewGuid(),
                Guid.NewGuid(),
                1m,
                1m,
                Agora));
    }
}

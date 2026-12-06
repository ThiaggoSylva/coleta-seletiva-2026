using ColetaSeletiva.Domain.Pontos;

namespace ColetaSeletiva.Domain.Tests.Pontos;

[TestClass]
public sealed class CalculoDePontosTests
{
    [TestMethod]
    public void Papel_usa_o_piso_do_total()
    {
        Assert.AreEqual(8, CalculoDePontos.Calcular(4.250m, 2m));
    }

    [TestMethod]
    public void Oleo_credita_por_litro()
    {
        Assert.AreEqual(15, CalculoDePontos.Calcular(3.000m, 5m));
    }

    [TestMethod]
    public void Total_menor_que_um_ponto_credita_zero()
    {
        Assert.AreEqual(0, CalculoDePontos.Calcular(0.499m, 2m));
    }

    [TestMethod]
    public void Fator_zero_credita_zero()
    {
        Assert.AreEqual(0, CalculoDePontos.Calcular(10m, 0m));
    }

    [TestMethod]
    public void Quantidade_negativa_e_recusada()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CalculoDePontos.Calcular(-1m, 2m));
    }

    [TestMethod]
    public void Fator_negativo_e_recusado()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CalculoDePontos.Calcular(1m, -2m));
    }
}

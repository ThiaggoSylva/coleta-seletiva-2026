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

    [TestMethod]
    public void Ajuste_de_um_quilo_no_papel_gera_correcao_de_menos_dois()
    {
        // Registro de 4,250 kg a 2 pontos/kg: 8 creditados. Ajuste de −1,000 kg
        // recalcula o total para 3,250 kg, que vale 6 pontos (CA-03).
        var totalAposAjuste = 4.250m - 1.000m;
        var recalculados = CalculoDePontos.Calcular(totalAposAjuste, 2m);

        var correcao = CalculoDePontos.CalcularCorrecao(
            recalculados,
            pontosJaCreditados: 8,
            saldoDisponivel: 8);

        Assert.AreEqual(6, recalculados);
        Assert.AreEqual(-2, correcao.PontosDaCorrecao);
        Assert.AreEqual(0, correcao.PontosDaPendencia);
    }

    [TestMethod]
    public void Correcao_maior_que_o_saldo_zera_o_saldo_e_gera_pendencia()
    {
        var correcao = CalculoDePontos.CalcularCorrecao(
            pontosRecalculados: 0,
            pontosJaCreditados: 8,
            saldoDisponivel: 5);

        Assert.AreEqual(-5, correcao.PontosDaCorrecao);
        Assert.AreEqual(3, correcao.PontosDaPendencia);
    }

    [TestMethod]
    public void Correcao_com_saldo_zero_gera_apenas_pendencia()
    {
        var correcao = CalculoDePontos.CalcularCorrecao(
            pontosRecalculados: 0,
            pontosJaCreditados: 8,
            saldoDisponivel: 0);

        Assert.AreEqual(0, correcao.PontosDaCorrecao);
        Assert.AreEqual(8, correcao.PontosDaPendencia);
    }

    [TestMethod]
    public void Correcao_positiva_nao_gera_pendencia()
    {
        var correcao = CalculoDePontos.CalcularCorrecao(
            pontosRecalculados: 10,
            pontosJaCreditados: 8,
            saldoDisponivel: 0);

        Assert.AreEqual(2, correcao.PontosDaCorrecao);
        Assert.AreEqual(0, correcao.PontosDaPendencia);
    }

    [TestMethod]
    public void Pontos_recalculados_negativos_sao_recusados()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CalculoDePontos.CalcularCorrecao(-1, 8, 8));
    }
}

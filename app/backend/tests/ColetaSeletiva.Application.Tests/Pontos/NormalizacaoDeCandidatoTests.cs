using ColetaSeletiva.Application.Pontos;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ColetaSeletiva.Application.Tests.Pontos;

[TestClass]
public sealed class NormalizacaoDeCandidatoTests
{
    [TestMethod]
    public void Normalizar_RemoveAcentosEColapsaEspacos()
    {
        Assert.AreEqual("ponto de coleta a", NormalizacaoDeCandidato.Normalizar("  Ponto   de Coleta Á  "));
    }

    [TestMethod]
    public void Normalizar_VazioRetornaVazio()
    {
        Assert.AreEqual(string.Empty, NormalizacaoDeCandidato.Normalizar(null));
        Assert.AreEqual(string.Empty, NormalizacaoDeCandidato.Normalizar("   "));
    }

    [TestMethod]
    public void ParametrosDeDeduplicacao_RaioTotalEh50MaisTolerancia()
    {
        Assert.AreEqual(50.5, ParametrosDeDeduplicacao.RaioTotalMetros, 0.0001);
    }
}
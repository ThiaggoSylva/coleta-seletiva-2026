using ColetaSeletiva.Domain.Retiradas;

namespace ColetaSeletiva.Domain.Tests.Retiradas;

/// <summary>
/// Ordem sugerida por vizinho mais próximo, determinística e com retiradas
/// sem coordenadas ao final (RF-12; RN-05; CA-07).
/// </summary>
[TestClass]
public sealed class SugestaoDeOrdemTests
{
    private static readonly Guid IdA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid IdB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid IdC = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid IdD = Guid.Parse("44444444-4444-4444-4444-444444444444");

    [TestMethod]
    public void Coordenadas_fixas_seguem_o_vizinho_mais_proximo_a_partir_do_primeiro()
    {
        var ordem = SugestaoDeOrdem.Sugerir(
        [
            new PontoDaRota(IdA, 0, 0),
            new PontoDaRota(IdB, 0, 0.01),
            new PontoDaRota(IdC, 0, 0.1),
            new PontoDaRota(IdD, 0.05, 0.05),
        ]);

        CollectionAssert.AreEqual(
            new[] { IdA, IdB, IdD, IdC },
            ordem.ToArray(),
            "A sequência deve começar em A, seguir para B, depois D e terminar em C.");
    }

    [TestMethod]
    public void Retiradas_sem_coordenadas_vao_ao_final()
    {
        var ordem = SugestaoDeOrdem.Sugerir(
        [
            new PontoDaRota(IdA, 0, 0),
            new PontoDaRota(IdB, 0, 0.01),
            new PontoDaRota(IdC, null, null),
            new PontoDaRota(IdD, null, null),
        ]);

        CollectionAssert.AreEqual(
            new[] { IdA, IdB, IdC, IdD },
            ordem.ToArray(),
            "As retiradas sem coordenadas ficam ao final, ordenadas pelo identificador.");
    }

    [TestMethod]
    public void Empate_e_desempatado_pelo_identificador()
    {
        var ordem = SugestaoDeOrdem.Sugerir(
        [
            new PontoDaRota(IdA, 0, 0),
            new PontoDaRota(IdB, 0, 0.01),
            new PontoDaRota(IdC, 0, -0.01),
        ]);

        CollectionAssert.AreEqual(
            new[] { IdA, IdB, IdC },
            ordem.ToArray(),
            "Pontos equidistantes são desempatados pelo identificador, e B é o menor.");
    }

    [TestMethod]
    public void Somente_sem_coordenadas_ordena_pelo_identificador()
    {
        var ordem = SugestaoDeOrdem.Sugerir(
        [
            new PontoDaRota(IdD, null, null),
            new PontoDaRota(IdB, null, null),
            new PontoDaRota(IdC, null, null),
        ]);

        CollectionAssert.AreEqual(
            new[] { IdB, IdC, IdD },
            ordem.ToArray());
    }

    [TestMethod]
    public void Rejeita_identificador_repetido_e_coordenada_incompleta()
    {
        Assert.ThrowsExactly<ArgumentException>(
            () => SugestaoDeOrdem.Sugerir(
            [
                new PontoDaRota(IdA, 0, 0),
                new PontoDaRota(IdA, 0, 0.01),
            ]));

        Assert.ThrowsExactly<ArgumentException>(
            () => SugestaoDeOrdem.Sugerir(
            [
                new PontoDaRota(IdA, 0, null),
            ]));
    }

    [TestMethod]
    public void Distancia_haversine_confere_para_um_grau_de_latitude()
    {
        var distancia = SugestaoDeOrdem.DistanciaEmMetros(
            new PontoDaRota(IdA, 0, 0),
            new PontoDaRota(IdB, 1, 0));

        Assert.AreEqual(
            111_195d,
            distancia,
            200d,
            "Um grau de latitude equivale a aproximadamente 111,2 km.");
    }
}

using ColetaSeletiva.Application.Pontos;

namespace ColetaSeletiva.Application.Tests.Pontos;

[TestClass]
public sealed class ConfiguracaoDeNiveisTests
{
    [TestMethod]
    public void Configuracao_vazia_e_valida()
    {
        var configuracao = new ConfiguracaoDeNiveis([]);

        configuracao.Validar();
    }

    [TestMethod]
    public void Configuracao_crescente_e_valida()
    {
        var configuracao = new ConfiguracaoDeNiveis(
        [
            new FaixaDeNivelConfigurada("Semente", 0),
            new FaixaDeNivelConfigurada("Broto", 100),
            new FaixaDeNivelConfigurada("Árvore", 500),
        ]);

        configuracao.Validar();
    }

    [TestMethod]
    public void Minimos_repetidos_impedem_a_semeadura()
    {
        var configuracao = new ConfiguracaoDeNiveis(
        [
            new FaixaDeNivelConfigurada("Semente", 0),
            new FaixaDeNivelConfigurada("Broto", 0),
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(configuracao.Validar);
    }

    [TestMethod]
    public void Minimos_fora_de_ordem_impedem_a_semeadura()
    {
        var configuracao = new ConfiguracaoDeNiveis(
        [
            new FaixaDeNivelConfigurada("Broto", 100),
            new FaixaDeNivelConfigurada("Semente", 0),
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(configuracao.Validar);
    }

    [TestMethod]
    public void Nome_repetido_impede_a_semeadura()
    {
        var configuracao = new ConfiguracaoDeNiveis(
        [
            new FaixaDeNivelConfigurada("Semente", 0),
            new FaixaDeNivelConfigurada("semente", 100),
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(configuracao.Validar);
    }

    [TestMethod]
    public void Faixa_sem_nome_impede_a_semeadura()
    {
        var configuracao = new ConfiguracaoDeNiveis(
        [
            new FaixaDeNivelConfigurada(" ", 0),
        ]);

        Assert.ThrowsExactly<InvalidOperationException>(configuracao.Validar);
    }

    [TestMethod]
    public void Nivel_usa_a_ultima_faixa_alcancada()
    {
        IReadOnlyList<FaixaDeNivelDoCidadao> faixas =
        [
            new("Semente", 0),
            new("Broto", 100),
            new("Árvore", 500),
        ];

        var nivel = ConfiguracaoDeNiveis.DerivarNivel(faixas, 250);
        var proxima = ConfiguracaoDeNiveis.DerivarProximaFaixa(faixas, 250);

        Assert.IsNotNull(nivel);
        Assert.AreEqual("Broto", nivel.Nome);
        Assert.IsNotNull(proxima);
        Assert.AreEqual(500, proxima.PontosMinimos);
    }

    [TestMethod]
    public void Sem_faixa_alcancada_nao_ha_nivel_mas_ha_proxima_faixa()
    {
        IReadOnlyList<FaixaDeNivelDoCidadao> faixas =
        [
            new("Semente", 10),
        ];

        var nivel = ConfiguracaoDeNiveis.DerivarNivel(faixas, 0);
        var proxima = ConfiguracaoDeNiveis.DerivarProximaFaixa(faixas, 0);

        Assert.IsNull(nivel);
        Assert.IsNotNull(proxima);
        Assert.AreEqual(10, proxima.PontosMinimos);
    }

    [TestMethod]
    public void Sem_faixas_nao_ha_nivel()
    {
        IReadOnlyList<FaixaDeNivelDoCidadao> faixas = [];

        Assert.IsNull(ConfiguracaoDeNiveis.DerivarNivel(faixas, 100));
        Assert.IsNull(ConfiguracaoDeNiveis.DerivarProximaFaixa(faixas, 100));
    }
}

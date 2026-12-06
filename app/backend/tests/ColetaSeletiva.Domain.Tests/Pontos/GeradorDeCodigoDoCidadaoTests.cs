using ColetaSeletiva.Domain.Pontos;

namespace ColetaSeletiva.Domain.Tests.Pontos;

[TestClass]
public sealed class GeradorDeCodigoDoCidadaoTests
{
    private const string AlfabetoBase = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const string AlfabetoComVerificador = AlfabetoBase + "*~$=U";

    [TestMethod]
    public void Codigo_gerado_tem_oito_simbolos_e_um_verificador()
    {
        var codigo = GeradorDeCodigoDoCidadao.Gerar();

        Assert.AreEqual(GeradorDeCodigoDoCidadao.Tamanho, codigo.Length);
        Assert.IsTrue(codigo[..GeradorDeCodigoDoCidadao.QuantidadeDeSimbolos]
            .All(AlfabetoBase.Contains));
        Assert.IsTrue(AlfabetoComVerificador.Contains(codigo[^1]));
    }

    [TestMethod]
    public void Codigo_gerado_passa_na_verificacao()
    {
        for (var repeticao = 0; repeticao < 50; repeticao++)
        {
            var codigo = GeradorDeCodigoDoCidadao.Gerar();

            Assert.IsTrue(
                GeradorDeCodigoDoCidadao.Verificar(codigo),
                $"O código gerado {codigo} deveria ser válido.");
        }
    }

    [TestMethod]
    public void Codigo_gerado_nao_usa_letras_ambiguas()
    {
        for (var repeticao = 0; repeticao < 50; repeticao++)
        {
            var codigo = GeradorDeCodigoDoCidadao.Gerar();

            Assert.IsFalse(codigo[..^1].Any(caractere => caractere is 'I' or 'L' or 'O' or 'U'));
        }
    }

    [TestMethod]
    public void Verificador_alterado_e_recusado()
    {
        var codigo = GeradorDeCodigoDoCidadao.Gerar();
        var verificador = codigo[^1];
        var outro = AlfabetoComVerificador.First(caractere => caractere != verificador);

        Assert.IsFalse(GeradorDeCodigoDoCidadao.Verificar(codigo[..^1] + outro));
    }

    [TestMethod]
    public void Tamanho_fora_do_padrao_e_recusado()
    {
        Assert.IsFalse(GeradorDeCodigoDoCidadao.Verificar("123"));
        Assert.IsFalse(GeradorDeCodigoDoCidadao.Verificar(string.Empty));
        Assert.IsFalse(GeradorDeCodigoDoCidadao.Verificar("         "));
    }

    [TestMethod]
    public void Normalizacao_corrige_ambiguidades_e_separadores()
    {
        Assert.AreEqual("011", GeradorDeCodigoDoCidadao.Normalizar(" o-i l "));
    }

    [TestMethod]
    public void Codigo_digitado_em_minusculas_continua_valido()
    {
        var codigo = GeradorDeCodigoDoCidadao.Gerar();

        Assert.IsTrue(GeradorDeCodigoDoCidadao.Verificar(codigo.ToLowerInvariant()));
    }
}

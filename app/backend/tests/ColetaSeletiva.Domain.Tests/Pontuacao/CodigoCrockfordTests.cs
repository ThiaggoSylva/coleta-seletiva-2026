using ColetaSeletiva.Domain.Pontuacao;

namespace ColetaSeletiva.Domain.Tests.Pontuacao;

[TestClass]
public sealed class CodigoCrockfordTests
{
    private static readonly Guid CidadaoId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly DateTimeOffset Agora = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Gerar_produz_codigo_valido_com_digito_verificador()
    {
        for (var tentativa = 0; tentativa < 50; tentativa++)
        {
            var codigo = CodigoCrockford.Gerar();

            Assert.AreEqual(CodigoCrockford.TamanhoTotal, codigo.Length);
            Assert.IsTrue(CodigoCrockford.EhValido(codigo), codigo);
            Assert.IsFalse(codigo.Contains('I'));
            Assert.IsFalse(codigo.Contains('L'));
            Assert.IsFalse(codigo.Contains('O'));
        }
    }

    [TestMethod]
    public void Normalizar_remove_separadores_e_aplica_ambiguidades()
    {
        Assert.AreEqual("ABC123", CodigoCrockford.Normalizar(" abc-123 "));
        Assert.AreEqual("1010", CodigoCrockford.Normalizar("IOL0"));
        Assert.AreEqual("V", CodigoCrockford.Normalizar("U"));
        Assert.AreEqual(string.Empty, CodigoCrockford.Normalizar(null));
    }

    [TestMethod]
    public void EhValido_rejeita_tamanho_errado_caractere_invalido_e_digito_trocado()
    {
        var codigo = CodigoCrockford.Gerar();
        var corpo = codigo[..CodigoCrockford.TamanhoDoCorpo];

        Assert.IsFalse(CodigoCrockford.EhValido(corpo));
        Assert.IsFalse(CodigoCrockford.EhValido("!!!!!!!!!!!!"));
        Assert.IsFalse(CodigoCrockford.EhValido(null));

        var digito = codigo[^1];
        var trocado = digito == '0' ? '1' : '0';
        Assert.IsFalse(CodigoCrockford.EhValido(corpo + trocado));
    }

    [TestMethod]
    public void Codigo_do_cidadao_nasce_ativo_e_geracao_invalida_o_anterior()
    {
        var primeiro = CodigoDoCidadao.Gerar(CidadaoId, Agora);

        Assert.IsTrue(primeiro.Ativo);
        Assert.IsNull(primeiro.InvalidadoEmUtc);
        Assert.IsTrue(CodigoCrockford.EhValido(primeiro.Codigo));

        primeiro.Invalidar(Agora.AddDays(1));

        Assert.IsFalse(primeiro.Ativo);
        Assert.AreEqual(Agora.AddDays(1), primeiro.InvalidadoEmUtc);

        Assert.ThrowsExactly<ArgumentException>(() => CodigoDoCidadao.Gerar(Guid.Empty, Agora));
    }
}

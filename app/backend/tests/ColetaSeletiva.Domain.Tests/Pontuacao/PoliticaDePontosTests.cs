using ColetaSeletiva.Domain.Pontuacao;

namespace ColetaSeletiva.Domain.Tests.Pontuacao;

[TestClass]
public sealed class PoliticaDePontosTests
{
    private static readonly Guid CidadaoId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OrganizacaoId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid VolumeId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly DateTimeOffset Agora = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Calcular_aplica_o_piso_do_produto_em_inteiros()
    {
        Assert.AreEqual(8, PoliticaDePontos.Calcular(4.250m, 2m));
        Assert.AreEqual(15, PoliticaDePontos.Calcular(3.000m, 5m));
        Assert.AreEqual(0, PoliticaDePontos.Calcular(0.400m, 2m));
    }

    [TestMethod]
    public void Calcular_rejeita_quantidade_ou_fator_nao_positivo()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.Calcular(0m, 2m));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.Calcular(1m, 0m));
    }

    [TestMethod]
    public void Correcao_de_ajuste_recalcula_pelo_total_e_subtrai_o_ja_creditado()
    {
        // 4,250 kg de papel a 2 pontos/kg geram 8 pontos; com -1,000 kg o total
        // passa a 3,250 kg e o recálculo é 6, portanto a correção é -2.
        Assert.AreEqual(-2, PoliticaDePontos.DiferencaDeCorrecao(8, 3.250m, 2m));
        Assert.AreEqual(0, PoliticaDePontos.DiferencaDeCorrecao(6, 3.250m, 2m));
    }

    [TestMethod]
    public void Correcao_rejeita_entradas_invalidas()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.DiferencaDeCorrecao(-1, 1m, 2m));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.DiferencaDeCorrecao(0, -1m, 2m));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.DiferencaDeCorrecao(0, 1m, 0m));
    }

    [TestMethod]
    public void Limitar_ao_saldo_separa_desconto_e_excedente_em_pendencia()
    {
        Assert.AreEqual((-2, 0), PoliticaDePontos.LimitarAoSaldo(-2, 10));
        Assert.AreEqual((0, 0), PoliticaDePontos.LimitarAoSaldo(0, 10));
        Assert.AreEqual((-1, -1), PoliticaDePontos.LimitarAoSaldo(-2, 1));
        Assert.AreEqual((0, -2), PoliticaDePontos.LimitarAoSaldo(-2, 0));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => PoliticaDePontos.LimitarAoSaldo(-2, -1));
    }

    [TestMethod]
    public void Credito_copia_o_fator_e_calcula_o_piso()
    {
        var lancamento = LancamentoPontos.Creditar(
            CidadaoId,
            OrganizacaoId,
            VolumeId,
            2m,
            4.250m,
            Agora);

        Assert.AreEqual(TipoLancamentoPontos.Credito, lancamento.Tipo);
        Assert.AreEqual(8, lancamento.Pontos);
        Assert.AreEqual(2m, lancamento.FatorCopiado);
        Assert.AreEqual(VolumeId, lancamento.RegistroVolumeId);
        Assert.IsTrue(lancamento.AfetaAcumulado);
        Assert.AreEqual(Agora, lancamento.CriadoEmUtc);
    }

    [TestMethod]
    public void Credito_exige_resultado_positivo()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoPontos.Creditar(CidadaoId, OrganizacaoId, VolumeId, 2m, 0.400m, Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoPontos.Creditar(CidadaoId, OrganizacaoId, VolumeId, 2m, 0m, Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoPontos.Creditar(CidadaoId, OrganizacaoId, VolumeId, 0m, 1m, Agora));
    }

    [TestMethod]
    public void Correcao_e_pendencia_exigem_diferenca_e_excedente_com_sinal()
    {
        var correcao = LancamentoPontos.Corrigir(
            CidadaoId,
            OrganizacaoId,
            VolumeId,
            -2,
            "  Ajuste de volume  ",
            Agora);

        Assert.AreEqual(TipoLancamentoPontos.Correcao, correcao.Tipo);
        Assert.AreEqual(-2, correcao.Pontos);
        Assert.AreEqual("Ajuste de volume", correcao.Motivo);
        Assert.IsTrue(correcao.AfetaAcumulado);

        var pendencia = LancamentoPontos.RegistrarPendencia(
            CidadaoId,
            OrganizacaoId,
            VolumeId,
            -1,
            "Saldo insuficiente",
            Agora);

        Assert.AreEqual(TipoLancamentoPontos.Pendencia, pendencia.Tipo);
        Assert.AreEqual(-1, pendencia.Pontos);
        Assert.IsFalse(pendencia.AfetaAcumulado);

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoPontos.Corrigir(CidadaoId, OrganizacaoId, VolumeId, 0, "motivo", Agora));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => LancamentoPontos.RegistrarPendencia(CidadaoId, OrganizacaoId, VolumeId, 1, "motivo", Agora));
        Assert.ThrowsExactly<ArgumentException>(
            () => LancamentoPontos.Corrigir(Guid.Empty, OrganizacaoId, VolumeId, -1, "motivo", Agora));
    }
}

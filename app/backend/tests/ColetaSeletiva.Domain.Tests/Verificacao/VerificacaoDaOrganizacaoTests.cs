using ColetaSeletiva.Domain.Verificacao;

namespace ColetaSeletiva.Domain.Tests.Verificacao;

[TestClass]
public sealed class VerificacaoDaOrganizacaoTests
{
    [TestMethod]
    public void Transicoes_permitidas_partem_de_nao_verificada()
    {
        VerificacaoDaOrganizacao.ValidarTransicao(
            EstadoDeVerificacao.NaoVerificada,
            EstadoDeVerificacao.EmAnalise,
            null);

        VerificacaoDaOrganizacao.ValidarTransicao(
            EstadoDeVerificacao.EmAnalise,
            EstadoDeVerificacao.Verificada,
            null);
    }

    [TestMethod]
    public void Transicao_invalida_e_recusada()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            VerificacaoDaOrganizacao.ValidarTransicao(
                EstadoDeVerificacao.NaoVerificada,
                EstadoDeVerificacao.Verificada,
                null));
    }

    [TestMethod]
    public void Rejeitar_e_revogar_exigem_motivo()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            VerificacaoDaOrganizacao.ValidarTransicao(
                EstadoDeVerificacao.EmAnalise,
                EstadoDeVerificacao.Rejeitada,
                "  "));

        Assert.ThrowsExactly<ArgumentException>(() =>
            VerificacaoDaOrganizacao.ValidarTransicao(
                EstadoDeVerificacao.Verificada,
                EstadoDeVerificacao.NaoVerificada,
                null));
    }

    [TestMethod]
    public void Criar_preserva_motivo_e_ator()
    {
        var organizacaoId = Guid.NewGuid();
        var atorId = Guid.NewGuid();

        var registro = VerificacaoDaOrganizacao.Criar(
            organizacaoId,
            EstadoDeVerificacao.Rejeitada,
            " Documentos incompletos ",
            atorId,
            new DateTimeOffset(2026, 12, 12, 12, 0, 0, TimeSpan.Zero));

        Assert.AreEqual(organizacaoId, registro.OrganizacaoId);
        Assert.AreEqual(atorId, registro.AtorUsuarioId);
        Assert.AreEqual("Documentos incompletos", registro.Motivo);
        Assert.AreEqual(EstadoDeVerificacao.Rejeitada, registro.Estado);
    }
}

using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Domain.Emails;
using FluentResults;
using Moq;

namespace ColetaSeletiva.Application.Tests.Emails;

[TestClass]
public sealed class ManipuladoresDeEmailsTests
{
    private static readonly Guid CidadaoId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid OrganizacaoId = Guid.Parse("aaaaaaaa-1111-2222-3333-444444444444");

    [TestMethod]
    public async Task Preferencias_de_um_cidadao_nao_aceitam_escopo_de_organizacao()
    {
        var porta = new Mock<IPreferenciasDeEmail>();
        var handler = new ObterPreferenciasDeEmailHandler(
            new ContextoDeTeste
            {
                Autenticado = true,
                EscopoValido = true,
                EhCidadao = false,
                OrganizacaoId = OrganizacaoId,
            },
            porta.Object);

        var resultado = await handler.ExecutarAsync();

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors[0]);
        porta.Verify(
            item => item.ObterAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Preferencias_usam_o_usuario_do_token_e_nunca_um_id_externo()
    {
        var porta = new Mock<IPreferenciasDeEmail>();
        porta
            .Setup(item => item.ObterAsync(CidadaoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PreferenciasDeEmailResposta(
                "cidadao@example.org",
                true,
                [new PreferenciaDeEmailResposta(TipoDeEmail.RetiradaAgendada, true)]));

        var handler = new ObterPreferenciasDeEmailHandler(
            new ContextoDeTeste
            {
                Autenticado = true,
                EscopoValido = true,
                EhCidadao = true,
                UsuarioId = CidadaoId,
            },
            porta.Object);

        var resultado = await handler.ExecutarAsync();

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual("cidadao@example.org", resultado.Value.Email);
        Assert.AreEqual(TipoDeEmail.RetiradaAgendada, resultado.Value.Preferencias[0].Tipo);
    }

    [TestMethod]
    public async Task Atualizacao_rejeita_evento_que_nao_pode_ser_configurado()
    {
        var porta = new Mock<IPreferenciasDeEmail>();
        var handler = new AtualizarPreferenciasDeEmailHandler(
            new ContextoDeTeste
            {
                Autenticado = true,
                EscopoValido = true,
                EhCidadao = true,
                UsuarioId = CidadaoId,
            },
            porta.Object,
            new AtualizarPreferenciasDeEmailValidator());

        var resultado = await handler.ExecutarAsync(new AtualizarPreferenciasDeEmailEntrada(
            [new PreferenciaDeEmailEntrada(TipoDeEmail.ConfirmacaoDeEmail, true)]));

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeValidacao>(resultado.Errors[0]);
        porta.Verify(
            item => item.AtualizarAsync(
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyCollection<PreferenciaDeEmailEntrada>>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Atualizacao_valida_repassa_ao_cidadao_autenticado()
    {
        var porta = new Mock<IPreferenciasDeEmail>();
        porta
            .Setup(item => item.AtualizarAsync(
                CidadaoId,
                It.IsAny<IReadOnlyCollection<PreferenciaDeEmailEntrada>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(new PreferenciasDeEmailResposta(
                "cidadao@example.org",
                false,
                [new PreferenciaDeEmailResposta(TipoDeEmail.RetiradaColetada, false)])));

        var handler = new AtualizarPreferenciasDeEmailHandler(
            new ContextoDeTeste
            {
                Autenticado = true,
                EscopoValido = true,
                EhCidadao = true,
                UsuarioId = CidadaoId,
            },
            porta.Object,
            new AtualizarPreferenciasDeEmailValidator());

        var resultado = await handler.ExecutarAsync(new AtualizarPreferenciasDeEmailEntrada(
            [new PreferenciaDeEmailEntrada(TipoDeEmail.RetiradaColetada, false)]));

        Assert.IsTrue(resultado.IsSuccess);
        Assert.IsFalse(resultado.Value.Preferencias[0].Ativo);
        porta.Verify(
            item => item.AtualizarAsync(
                CidadaoId,
                It.IsAny<IReadOnlyCollection<PreferenciaDeEmailEntrada>>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task Descadastro_sem_token_falha_antes_de_consultar_a_porta()
    {
        var porta = new Mock<IPreferenciasDeEmail>();
        var handler = new DescadastrarEmailHandler(porta.Object);

        var resultado = await handler.ExecutarAsync(" ");

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeValidacao>(resultado.Errors[0]);
        porta.Verify(
            item => item.DescadastrarAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Confirmacao_sem_token_falha_com_erro_de_validacao()
    {
        var porta = new Mock<IConfirmacaoDeEmail>();
        var handler = new ConfirmarEmailHandler(porta.Object);

        var resultado = await handler.ExecutarAsync(string.Empty);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeValidacao>(resultado.Errors[0]);
    }

    [TestMethod]
    public void Templates_escapam_html_do_conteudo()
    {
        var (_, texto, html) = TemplatesDeEmail.EventoDeRetirada(
            TipoDeEmail.RetiradaAgendada,
            "Titulo <script>",
            "Mensagem com <b>negrito</b>",
            "http://localhost/emails/descadastrar?token=abc");

        Assert.IsTrue(texto.Contains("Titulo <script>", StringComparison.Ordinal));
        Assert.IsFalse(html.Contains("<script>", StringComparison.Ordinal));
        Assert.IsTrue(html.Contains("&lt;script&gt;", StringComparison.Ordinal));
    }

    private sealed class ContextoDeTeste : ITenantContext
    {
        public bool Autenticado { get; init; }

        public bool EscopoValido { get; init; }

        public bool EhCidadao { get; init; }

        public Guid? UsuarioId { get; init; }

        public Guid? OrganizacaoId { get; init; }
    }
}

using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Application.Seguranca;
using Moq;

namespace ColetaSeletiva.Application.Tests.Pontos;

[TestClass]
public sealed class ExtratoDePontosHandlersTests
{
    private static readonly Guid CidadaoId = Guid.Parse("cccccccc-3333-3333-3333-333333333333");
    private static readonly Guid LancamentoId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");

    [TestMethod]
    public async Task Cidadao_recebe_o_proprio_extrato_paginado()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandler().ExecutarAsync(pagina: 2, tamanhoPagina: 5);

        Assert.IsTrue(resultado.IsSuccess);
        cenario.Extrato.Verify(extrato => extrato.ObterAsync(
            CidadaoId,
            2,
            5,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Administrador_nao_consulta_o_extrato()
    {
        var cenario = new Cenario(ehCidadao: false);

        var resultado = await cenario.ObterHandler().ExecutarAsync();

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors.Single());
        cenario.Extrato.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Pagina_invalida_falha_sem_consultar_o_extrato()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandler().ExecutarAsync(pagina: 0);

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            "pagina",
            resultado.Errors.OfType<ErroDeValidacao>().Single().Campo);
        cenario.Extrato.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Tamanho_de_pagina_acima_do_limite_falha_sem_consultar_o_extrato()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandler().ExecutarAsync(
            tamanhoPagina: ObterExtratoDePontosHandler.TamanhoMaximoDaPagina + 1);

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            "tamanhoPagina",
            resultado.Errors.OfType<ErroDeValidacao>().Single().Campo);
        cenario.Extrato.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Tamanho_de_pagina_nao_positivo_usa_o_padrao()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandler().ExecutarAsync(tamanhoPagina: 0);

        Assert.IsTrue(resultado.IsSuccess);
        cenario.Extrato.Verify(extrato => extrato.ObterAsync(
            CidadaoId,
            1,
            ObterExtratoDePontosHandler.TamanhoPadraoDaPagina,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Lancamento_de_outro_cidadao_nao_e_encontrado()
    {
        var cenario = new Cenario();
        cenario.Extrato
            .Setup(extrato => extrato.ObterLancamentoAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((LancamentoDoExtratoResposta?)null);

        var resultado = await cenario.ObterLancamentoHandler().ExecutarAsync(LancamentoId);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroNaoEncontrado>(resultado.Errors.Single());
    }

    [TestMethod]
    public async Task Lancamento_do_proprio_cidadao_e_retornado()
    {
        var cenario = new Cenario();
        cenario.Extrato
            .Setup(extrato => extrato.ObterLancamentoAsync(
                CidadaoId,
                LancamentoId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LancamentoDoExtratoResposta(
                LancamentoId,
                "Credito",
                8,
                2m,
                DateTimeOffset.UtcNow,
                null,
                Guid.NewGuid(),
                Guid.NewGuid(),
                4.25m,
                new TipoDoResiduoDoExtrato(Guid.NewGuid(), "papel", "Papel", "kg")));

        var resultado = await cenario.ObterLancamentoHandler().ExecutarAsync(LancamentoId);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(8, resultado.Value.Pontos);
        Assert.AreEqual("Credito", resultado.Value.Tipo);
    }

    private sealed class ContextoDeTeste : ITenantContext
    {
        public ContextoDeTeste(bool ehCidadao)
        {
            EhCidadao = ehCidadao;
        }

        public bool Autenticado => true;

        public bool EscopoValido => true;

        public bool EhCidadao { get; }

        public Guid? UsuarioId => CidadaoId;

        public Guid? OrganizacaoId => EhCidadao ? null : Guid.NewGuid();
    }

    private sealed class Cenario
    {
        public Cenario(bool ehCidadao = true)
        {
            Contexto = new ContextoDeTeste(ehCidadao);
            Extrato
                .Setup(extrato => extrato.ObterAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<int>(),
                    It.IsAny<int>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ExtratoDePontosResposta(
                    Itens: [],
                    Pagina: 1,
                    TamanhoPagina: 20,
                    Total: 0,
                    Saldo: 0,
                    PontosAcumulados: 0,
                    Nivel: null,
                    ProximoNivel: null,
                    PontosParaProximoNivel: null));
        }

        public ITenantContext Contexto { get; }

        public Mock<IExtratoDePontos> Extrato { get; } = new();

        public ObterExtratoDePontosHandler ObterHandler() =>
            new(Contexto, Extrato.Object);

        public ObterLancamentoDoExtratoHandler ObterLancamentoHandler() =>
            new(Contexto, Extrato.Object);
    }
}

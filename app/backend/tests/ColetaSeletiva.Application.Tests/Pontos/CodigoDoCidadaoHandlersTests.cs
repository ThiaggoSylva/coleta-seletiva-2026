using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using Moq;

namespace ColetaSeletiva.Application.Tests.Pontos;

[TestClass]
public sealed class CodigoDoCidadaoHandlersTests
{
    private static readonly Guid OrganizacaoDeTeste = Guid.Parse("dddddddd-4444-4444-4444-444444444444");
    private static readonly Guid CidadaoId = Guid.Parse("cccccccc-3333-3333-3333-333333333333");
    private static readonly Guid OperadorId = Guid.Parse("eeeeeeee-5555-5555-5555-555555555555");
    private static readonly DateTimeOffset Agora = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private const string CodigoDeTeste = "7Q2M4X9ZC";

    [TestMethod]
    public async Task Cidadao_obtem_o_proprio_codigo()
    {
        var cenario = new Cenario();
        cenario.Codigos
            .Setup(codigos => codigos.ObterOuGerarAsync(
                CidadaoId,
                Agora,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CodigoDoCidadaoResposta(CodigoDeTeste, Agora));

        var resultado = await cenario.ObterHandlerDeConsulta().ExecutarAsync();

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(CodigoDeTeste, resultado.Value.Codigo);
        Assert.AreEqual(Agora, resultado.Value.GeradoEmUtc);
    }

    [TestMethod]
    public async Task Equipe_da_organizacao_nao_consulta_codigo_de_cidadao()
    {
        var cenario = new Cenario(ehCidadao: false);

        var resultado = await cenario.ObterHandlerDeConsulta().ExecutarAsync();

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors.Single());
        cenario.Codigos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Regeneracao_invalida_o_anterior_e_devolve_o_novo()
    {
        var cenario = new Cenario();
        cenario.Codigos
            .Setup(codigos => codigos.RegenerarAsync(
                CidadaoId,
                Agora,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(new CodigoDoCidadaoResposta("8H3N5V7YB", Agora)));

        var resultado = await cenario.ObterHandlerDeRegeneracao().ExecutarAsync();

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual("8H3N5V7YB", resultado.Value.Codigo);
        cenario.Codigos.Verify(codigos => codigos.RegenerarAsync(
            CidadaoId,
            Agora,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Regeneracao_concorrente_devolve_conflito()
    {
        var cenario = new Cenario();
        cenario.Codigos
            .Setup(codigos => codigos.RegenerarAsync(
                It.IsAny<Guid>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<CodigoDoCidadaoResposta>(
                new ErroDeConflito(
                    CodigosDeErro.EstadoInvalido,
                    "Outro código foi gerado ao mesmo tempo. Tente novamente.")));

        var resultado = await cenario.ObterHandlerDeRegeneracao().ExecutarAsync();

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            CodigosDeErro.EstadoInvalido,
            resultado.Errors.OfType<ErroDeConflito>().Single().Codigo);
    }

    [TestMethod]
    public async Task Identificacao_devolve_apenas_o_minimo()
    {
        var cenario = new Cenario(ehCidadao: false);
        cenario.Codigos
            .Setup(codigos => codigos.IdentificarAsync(
                CodigoDeTeste,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(new CodigoIdentificadoResposta(CidadaoId, CodigoDeTeste)));

        var resultado = await cenario.ObterHandlerDeIdentificacao().ExecutarAsync(CodigoDeTeste);

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(CidadaoId, resultado.Value.CidadaoId);
        Assert.AreEqual(CodigoDeTeste, resultado.Value.Codigo);
    }

    [TestMethod]
    public async Task Codigo_desconhecido_responde_404_sem_dados_do_cidadao()
    {
        var cenario = new Cenario(ehCidadao: false);
        cenario.Codigos
            .Setup(codigos => codigos.IdentificarAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<CodigoIdentificadoResposta>(
                new ErroNaoEncontrado("Código não encontrado ou inativo.")));

        var resultado = await cenario.ObterHandlerDeIdentificacao().ExecutarAsync("ZZZZZZZZZ");

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroNaoEncontrado>(resultado.Errors.Single());
        Assert.IsFalse(resultado.Errors.Single().Message.Contains('@', StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Codigo_vazio_nao_chama_o_servico()
    {
        var cenario = new Cenario(ehCidadao: false);

        var resultado = await cenario.ObterHandlerDeIdentificacao().ExecutarAsync("  ");

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroNaoEncontrado>(resultado.Errors.Single());
        cenario.Codigos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Cidadao_nao_identifica_codigo_no_recebimento()
    {
        var cenario = new Cenario(ehCidadao: true);

        var resultado = await cenario.ObterHandlerDeIdentificacao().ExecutarAsync(CodigoDeTeste);

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors.Single());
        cenario.Codigos.VerifyNoOtherCalls();
    }

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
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

        public Guid? UsuarioId => EhCidadao ? CidadaoId : OperadorId;

        public Guid? OrganizacaoId => EhCidadao ? null : OrganizacaoDeTeste;
    }

    private sealed class Cenario
    {
        public Cenario(bool ehCidadao = true)
        {
            Contexto = new ContextoDeTeste(ehCidadao);
        }

        public ITenantContext Contexto { get; }

        public Mock<ICodigosDeCidadao> Codigos { get; } = new();

        public ObterCodigoDoCidadaoHandler ObterHandlerDeConsulta()
        {
            return new ObterCodigoDoCidadaoHandler(Contexto, Codigos.Object, new RelogioFixo());
        }

        public RegenerarCodigoDoCidadaoHandler ObterHandlerDeRegeneracao()
        {
            return new RegenerarCodigoDoCidadaoHandler(Contexto, Codigos.Object, new RelogioFixo());
        }

        public IdentificarCodigoDoCidadaoHandler ObterHandlerDeIdentificacao()
        {
            return new IdentificarCodigoDoCidadaoHandler(Contexto, Codigos.Object);
        }
    }
}

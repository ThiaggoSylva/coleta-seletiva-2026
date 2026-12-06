using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using Moq;

namespace ColetaSeletiva.Application.Tests.Fotos;

[TestClass]
public sealed class HandlersDeFotosTests
{
    private static readonly Guid OrganizacaoDeTeste = Guid.Parse("dddddddd-4444-4444-4444-444444444444");
    private static readonly Guid UsuarioDeTeste = Guid.Parse("eeeeeeee-5555-5555-5555-555555555555");
    private static readonly Guid PontoId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid FotoId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Agora = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task Upload_delega_para_o_servico_com_escopo_e_ator()
    {
        var cenario = new Cenario();
        await using var conteudo = new MemoryStream([1, 2, 3]);

        var resultado = await cenario.ObterHandlerDeEnvio().ExecutarAsync(
            PontoId,
            new EnviarFotoDoPontoEntrada(conteudo, "foto.jpg", "image/jpeg", 3),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsSuccess);
        cenario.Fotos.Verify(
            fotos => fotos.EnviarAsync(
                OrganizacaoDeTeste,
                UsuarioDeTeste,
                PontoId,
                It.Is<UploadDeFoto>(arquivo => arquivo.NomeDoArquivo == "foto.jpg"),
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task Upload_sem_arquivo_falha_antes_do_servico()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerDeEnvio().ExecutarAsync(
            PontoId,
            new EnviarFotoDoPontoEntrada(null, "foto.jpg", "image/jpeg", 0),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsTrue(resultado.Errors.OfType<ErroDeValidacao>().Any());
        cenario.Fotos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Cidadao_nao_envia_foto()
    {
        var cenario = new Cenario(new ContextoDeTeste(ehCidadao: true));
        await using var conteudo = new MemoryStream([1, 2, 3]);

        var resultado = await cenario.ObterHandlerDeEnvio().ExecutarAsync(
            PontoId,
            new EnviarFotoDoPontoEntrada(conteudo, "foto.jpg", "image/jpeg", 3),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors.Single());
        cenario.Fotos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Rejeicao_sem_motivo_falha_antes_do_servico()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerDeRejeicao().ExecutarAsync(
            PontoId,
            FotoId,
            new DecidirFotoEntrada("  "),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            nameof(DecidirFotoEntrada.Motivo),
            resultado.Errors.OfType<ErroDeValidacao>().Single().Campo);
        cenario.Fotos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Rejeicao_delega_com_motivo_normalizado()
    {
        var cenario = new Cenario();

        await cenario.ObterHandlerDeRejeicao().ExecutarAsync(
            PontoId,
            FotoId,
            new DecidirFotoEntrada(" Conteúdo inadequado "),
            Guid.NewGuid());

        cenario.Fotos.Verify(
            fotos => fotos.RejeitarAsync(
                OrganizacaoDeTeste,
                UsuarioDeTeste,
                PontoId,
                FotoId,
                "Conteúdo inadequado",
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task Remocao_sem_motivo_falha_antes_do_servico()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerDeRemocao().ExecutarAsync(
            PontoId,
            FotoId,
            new DecidirFotoEntrada(null),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        cenario.Fotos.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Aprovacao_e_listagem_delegam_com_o_escopo_da_organizacao()
    {
        var cenario = new Cenario();

        await cenario.ObterHandlerDeAprovacao().ExecutarAsync(
            PontoId,
            FotoId,
            Guid.NewGuid());
        await cenario.ObterHandlerDeListagem().ExecutarAsync(PontoId);

        cenario.Fotos.Verify(
            fotos => fotos.AprovarAsync(
                OrganizacaoDeTeste,
                UsuarioDeTeste,
                PontoId,
                FotoId,
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
        cenario.Fotos.Verify(
            fotos => fotos.ListarAsync(
                OrganizacaoDeTeste,
                PontoId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task Falha_do_servico_e_repassada_sem_alterar_o_erro()
    {
        var cenario = new Cenario(
            envio: Result.Fail<FotoDePontoResposta>(
                new ErroDeFormatoNaoSuportado("Arquivo inválido.")));
        await using var conteudo = new MemoryStream([1, 2, 3]);

        var resultado = await cenario.ObterHandlerDeEnvio().ExecutarAsync(
            PontoId,
            new EnviarFotoDoPontoEntrada(conteudo, "foto.jpg", "image/jpeg", 3),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeFormatoNaoSuportado>(resultado.Errors.Single());
    }

    [TestMethod]
    public async Task Consulta_publica_delega_sem_exigir_sessao()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerPublico().ExecutarAsync(PontoId, FotoId);

        Assert.IsTrue(resultado.IsSuccess);
        cenario.Fotos.Verify(
            fotos => fotos.ObterPublicaAsync(
                PontoId,
                FotoId,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static FotoDePontoResposta Resposta()
    {
        return new FotoDePontoResposta(
            FotoId,
            PontoId,
            "Pendente",
            "image/jpeg",
            1024,
            800,
            600,
            Agora,
            null,
            null);
    }

    private sealed class ContextoDeTeste : ITenantContext
    {
        public ContextoDeTeste(bool ehCidadao = false)
        {
            EhCidadao = ehCidadao;
        }

        public bool Autenticado => true;

        public bool EscopoValido => true;

        public bool EhCidadao { get; }

        public Guid? UsuarioId => UsuarioDeTeste;

        public Guid? OrganizacaoId => EhCidadao ? null : OrganizacaoDeTeste;
    }

    private sealed class Cenario
    {
        public Cenario(
            ITenantContext? contexto = null,
            Result<FotoDePontoResposta>? envio = null)
        {
            Contexto = contexto ?? new ContextoDeTeste();

            Fotos
                .Setup(fotos => fotos.EnviarAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<UploadDeFoto>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(envio ?? Result.Ok(Resposta()));
            Fotos
                .Setup(fotos => fotos.ListarAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Ok<IReadOnlyList<FotoDePontoResposta>>([Resposta()]));
            Fotos
                .Setup(fotos => fotos.AprovarAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Ok(Resposta()));
            Fotos
                .Setup(fotos => fotos.RejeitarAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Ok(Resposta()));
            Fotos
                .Setup(fotos => fotos.RemoverAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<string>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Ok(Resposta()));
            Fotos
                .Setup(fotos => fotos.ObterPublicaAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Result.Ok(new ConteudoDaFoto(new MemoryStream([1]), "image/jpeg")));
        }

        public ITenantContext Contexto { get; }

        public Mock<IFotosDePontos> Fotos { get; } = new();

        public EnviarFotoDoPontoHandler ObterHandlerDeEnvio()
        {
            return new EnviarFotoDoPontoHandler(
                Contexto,
                new EnviarFotoDoPontoValidator(),
                Fotos.Object);
        }

        public AprovarFotoDoPontoHandler ObterHandlerDeAprovacao()
        {
            return new AprovarFotoDoPontoHandler(Contexto, Fotos.Object);
        }

        public RejeitarFotoDoPontoHandler ObterHandlerDeRejeicao()
        {
            return new RejeitarFotoDoPontoHandler(
                Contexto,
                new RejeitarFotoDoPontoValidator(),
                Fotos.Object);
        }

        public RemoverFotoDoPontoHandler ObterHandlerDeRemocao()
        {
            return new RemoverFotoDoPontoHandler(
                Contexto,
                new RemoverFotoDoPontoValidator(),
                Fotos.Object);
        }

        public ListarFotosDoPontoHandler ObterHandlerDeListagem()
        {
            return new ListarFotosDoPontoHandler(Contexto, Fotos.Object);
        }

        public ObterFotoPublicaHandler ObterHandlerPublico()
        {
            return new ObterFotoPublicaHandler(Fotos.Object);
        }
    }
}

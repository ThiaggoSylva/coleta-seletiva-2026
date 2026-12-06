using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using Moq;

namespace ColetaSeletiva.Application.Tests.Pontos;

[TestClass]
public sealed class FatoresDePontosHandlersTests
{
    private static readonly Guid OrganizacaoDeTeste = Guid.Parse("dddddddd-4444-4444-4444-444444444444");
    private static readonly Guid AdministradorId = Guid.Parse("eeeeeeee-5555-5555-5555-555555555555");
    private static readonly Guid TipoPapel = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset Agora = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public async Task Definicao_valida_audita_e_commita()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerDeDefinicao().ExecutarAsync(
            EntradaValida(),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(1, resultado.Value.Count);
        Assert.AreEqual(AcoesAuditadas.FatoresDePontosAtualizados, cenario.EventoRegistrado?.Acao);
        Assert.AreEqual(EntidadesAuditadas.FatorDePontos, cenario.EventoRegistrado?.Entidade);
        cenario.Transacao.Verify(
            transacao => transacao.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [TestMethod]
    public async Task Vigencia_conflitante_desfaz_a_transacao_sem_auditar()
    {
        var cenario = new Cenario(
            Result.Fail<IReadOnlyList<FatorDePontosResposta>>(
                new ErroDeConflito(
                    CodigosDeErro.EstadoInvalido,
                    "Já existe fator iniciando nesta data para o tipo.")));

        var resultado = await cenario.ObterHandlerDeDefinicao().ExecutarAsync(
            EntradaValida(),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            CodigosDeErro.EstadoInvalido,
            resultado.Errors.OfType<ErroDeConflito>().Single().Codigo);
        cenario.Transacao.Verify(
            transacao => transacao.RollbackAsync(It.IsAny<CancellationToken>()),
            Times.Once);
        cenario.Transacao.Verify(
            transacao => transacao.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.IsNull(cenario.EventoRegistrado);
    }

    [TestMethod]
    public async Task Tipo_repetido_falha_na_validacao_sem_iniciar_transacao()
    {
        var cenario = new Cenario();
        var entrada = new DefinirFatoresDePontosEntrada(
        [
            new FatorDePontosEntrada(TipoPapel, 2m, new DateOnly(2026, 12, 1)),
            new FatorDePontosEntrada(TipoPapel, 3m, new DateOnly(2027, 1, 1)),
        ]);

        var resultado = await cenario.ObterHandlerDeDefinicao().ExecutarAsync(
            entrada,
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.AreEqual(
            nameof(DefinirFatoresDePontosEntrada.Fatores),
            resultado.Errors.OfType<ErroDeValidacao>().Single().Campo);
        cenario.UnidadeDeTrabalho.Verify(
            unidade => unidade.IniciarAsync(It.IsAny<CancellationToken>()),
            Times.Never);
        cenario.Fatores.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Fator_negativo_falha_na_validacao()
    {
        var cenario = new Cenario();
        var entrada = new DefinirFatoresDePontosEntrada(
        [
            new FatorDePontosEntrada(TipoPapel, -1m, new DateOnly(2026, 12, 1)),
        ]);

        var resultado = await cenario.ObterHandlerDeDefinicao().ExecutarAsync(
            entrada,
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        StringAssert.Contains(
            resultado.Errors.OfType<ErroDeValidacao>().Single().Campo,
            nameof(FatorDePontosEntrada.Fator));
        cenario.Fatores.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task Cidadao_nao_define_fatores()
    {
        var cenario = new Cenario(contexto: new ContextoDeTeste(ehCidadao: true));

        var resultado = await cenario.ObterHandlerDeDefinicao().ExecutarAsync(
            EntradaValida(),
            Guid.NewGuid());

        Assert.IsTrue(resultado.IsFailed);
        Assert.IsInstanceOfType<ErroDeAcessoNegado>(resultado.Errors.Single());
        cenario.Fatores.VerifyNoOtherCalls();
        cenario.UnidadeDeTrabalho.Verify(
            unidade => unidade.IniciarAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [TestMethod]
    public async Task Administrador_lista_os_fatores_da_organizacao()
    {
        var cenario = new Cenario();

        var resultado = await cenario.ObterHandlerDeListagem().ExecutarAsync();

        Assert.IsTrue(resultado.IsSuccess);
        Assert.AreEqual(1, resultado.Value.Count);
        cenario.Fatores.Verify(fatores => fatores.ListarAsync(
            OrganizacaoDeTeste,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static DefinirFatoresDePontosEntrada EntradaValida()
    {
        return new DefinirFatoresDePontosEntrada(
        [
            new FatorDePontosEntrada(TipoPapel, 2m, new DateOnly(2026, 12, 1)),
        ]);
    }

    private static IReadOnlyList<FatorDePontosResposta> Resposta()
    {
        return
        [
            new FatorDePontosResposta(
                Guid.NewGuid(),
                TipoPapel,
                "papel",
                "Papel",
                "kg",
                2m,
                new DateOnly(2026, 12, 1),
                null),
        ];
    }

    private sealed class RelogioFixo : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Agora;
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

        public Guid? UsuarioId => AdministradorId;

        public Guid? OrganizacaoId => EhCidadao ? null : OrganizacaoDeTeste;
    }

    private sealed class Cenario
    {
        public Cenario(
            Result<IReadOnlyList<FatorDePontosResposta>>? resposta = null,
            ITenantContext? contexto = null)
        {
            Contexto = contexto ?? new ContextoDeTeste();

            UnidadeDeTrabalho
                .Setup(unidade => unidade.IniciarAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(Transacao.Object);
            Transacao
                .Setup(transacao => transacao.CommitAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            Transacao
                .Setup(transacao => transacao.RollbackAsync(It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            Fatores
                .Setup(fatores => fatores.DefinirAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<IReadOnlyCollection<FatorDePontosEntrada>>(),
                    It.IsAny<DateTimeOffset>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(resposta ?? Result.Ok(Resposta()));
            Fatores
                .Setup(fatores => fatores.ListarAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Resposta());

            Auditoria
                .Setup(item => item.RegistrarAsync(
                    It.IsAny<EventoDeAuditoria>(),
                    It.IsAny<CancellationToken>()))
                .Callback<EventoDeAuditoria, CancellationToken>((evento, _) => EventoRegistrado = evento)
                .Returns(Task.CompletedTask);
        }

        public ITenantContext Contexto { get; }

        public Mock<IFatoresDePontos> Fatores { get; } = new();

        public Mock<IRegistroDeAuditoria> Auditoria { get; } = new();

        public Mock<IUnidadeDeTrabalho> UnidadeDeTrabalho { get; } = new();

        public Mock<ITransacao> Transacao { get; } = new();

        public EventoDeAuditoria? EventoRegistrado { get; private set; }

        public DefinirFatoresDePontosHandler ObterHandlerDeDefinicao()
        {
            return new DefinirFatoresDePontosHandler(
                Contexto,
                Auditoria.Object,
                UnidadeDeTrabalho.Object,
                new RelogioFixo(),
                new DefinirFatoresDePontosValidator(),
                Fatores.Object);
        }

        public ListarFatoresDePontosHandler ObterHandlerDeListagem()
        {
            return new ListarFatoresDePontosHandler(Contexto, Fatores.Object);
        }
    }
}

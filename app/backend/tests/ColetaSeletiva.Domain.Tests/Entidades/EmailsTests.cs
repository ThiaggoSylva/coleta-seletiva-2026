using ColetaSeletiva.Domain.Emails;

namespace ColetaSeletiva.Domain.Tests.Entidades;

[TestClass]
public sealed class MensagemEmailTests
{
    private static readonly Guid UsuarioId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid ReferenciaId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Criacao_normaliza_destinatario_e_inicia_pendente()
    {
        var mensagem = Criar();

        Assert.AreEqual("cidadao@example.org", mensagem.Destinatario);
        Assert.AreEqual(EstadoDaMensagem.Pendente, mensagem.Estado);
        Assert.AreEqual(0, mensagem.Tentativas);
        Assert.AreEqual(Agora, mensagem.ProximaTentativaEmUtc);
        Assert.IsTrue(mensagem.PodeReenviar(Agora));
    }

    [TestMethod]
    public void Falha_agenda_nova_tentativa_e_mantem_pendente()
    {
        var mensagem = Criar();

        mensagem.RegistrarFalha("smtp indisponivel", 3, Agora, TimeSpan.FromMinutes(2));

        Assert.AreEqual(EstadoDaMensagem.Pendente, mensagem.Estado);
        Assert.AreEqual(1, mensagem.Tentativas);
        Assert.AreEqual(Agora.AddMinutes(2), mensagem.ProximaTentativaEmUtc);
        Assert.IsFalse(mensagem.PodeReenviar(Agora));
        Assert.IsTrue(mensagem.PodeReenviar(Agora.AddMinutes(3)));
    }

    [TestMethod]
    public void Falha_no_limite_deixa_mensagem_em_erro_sem_perder_conteudo()
    {
        var mensagem = Criar();

        mensagem.RegistrarFalha("falha", 2, Agora, TimeSpan.Zero);
        mensagem.RegistrarFalha("falha", 2, Agora, TimeSpan.Zero);

        Assert.AreEqual(EstadoDaMensagem.Erro, mensagem.Estado);
        Assert.IsFalse(mensagem.PodeReenviar(Agora.AddHours(5)));
        Assert.AreEqual("Assunto", mensagem.Assunto);
    }

    [TestMethod]
    public void Envio_marca_enviada_e_limpa_ultimo_erro()
    {
        var mensagem = Criar();
        mensagem.RegistrarFalha("falha temporaria", 5, Agora, TimeSpan.FromMinutes(1));

        mensagem.RegistrarEnvio(Agora.AddMinutes(2));

        Assert.AreEqual(EstadoDaMensagem.Enviada, mensagem.Estado);
        Assert.AreEqual(Agora.AddMinutes(2), mensagem.EnviadaEmUtc);
        Assert.IsNull(mensagem.UltimoErro);
    }

    [TestMethod]
    public void Criacao_exige_destinatario_e_chave()
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            MensagemEmail.Criar(
                UsuarioId,
                " ",
                TipoDeEmail.RetiradaAgendada,
                ReferenciaId,
                "chave",
                "Assunto",
                "texto",
                "<p>texto</p>",
                Agora));

        Assert.ThrowsExactly<ArgumentException>(() =>
            MensagemEmail.Criar(
                UsuarioId,
                "cidadao@example.org",
                TipoDeEmail.RetiradaAgendada,
                ReferenciaId,
                " ",
                "Assunto",
                "texto",
                "<p>texto</p>",
                Agora));
    }

    private static MensagemEmail Criar() =>
        MensagemEmail.Criar(
            UsuarioId,
            " Cidadao@Example.org ",
            TipoDeEmail.RetiradaAgendada,
            ReferenciaId,
            "solicitacao:1:RetiradaAgendada",
            "Assunto",
            "texto",
            "<p>texto</p>",
            Agora);
}

[TestClass]
public sealed class ConfirmacaoDeEmailTests
{
    private static readonly Guid UsuarioId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Confirmacao_pendente_expira_e_nao_aceita_confirmacao_dupla()
    {
        var confirmacao = ConfirmacaoDeEmail.Criar(
            UsuarioId,
            "hash",
            Agora.AddHours(24),
            Agora);

        Assert.IsTrue(confirmacao.Pendente);
        Assert.IsFalse(confirmacao.Expirou(Agora.AddHours(23)));
        Assert.IsTrue(confirmacao.Expirou(Agora.AddHours(24)));

        confirmacao.Confirmar(Agora.AddMinutes(5));

        Assert.IsFalse(confirmacao.Pendente);
        Assert.AreEqual(Agora.AddMinutes(5), confirmacao.ConfirmadaEmUtc);
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            confirmacao.Confirmar(Agora.AddMinutes(6)));
    }

    [TestMethod]
    public void Invalidacao_marca_pendente_como_finalizada()
    {
        var confirmacao = ConfirmacaoDeEmail.Criar(
            UsuarioId,
            "hash",
            Agora.AddHours(24),
            Agora);

        confirmacao.Invalidar(Agora.AddMinutes(1));

        Assert.IsFalse(confirmacao.Pendente);
        Assert.AreEqual(Agora.AddMinutes(1), confirmacao.InvalidadaEmUtc);
    }

    [TestMethod]
    public void Criacao_exige_expiracao_posterior_a_criacao()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            ConfirmacaoDeEmail.Criar(UsuarioId, "hash", Agora, Agora));
    }
}

[TestClass]
public sealed class PreferenciaDeEmailTests
{
    private static readonly Guid UsuarioId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [TestMethod]
    public void Preferencia_so_aceita_eventos_de_retirada()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            PreferenciaDeEmail.Criar(UsuarioId, TipoDeEmail.ConfirmacaoDeEmail, true, Agora));

        var preferencia = PreferenciaDeEmail.Criar(
            UsuarioId,
            TipoDeEmail.RetiradaAgendada,
            true,
            Agora);

        preferencia.Definir(false, Agora.AddDays(1));

        Assert.IsFalse(preferencia.Ativo);
        Assert.AreEqual(Agora.AddDays(1), preferencia.AtualizadaEmUtc);
    }
}

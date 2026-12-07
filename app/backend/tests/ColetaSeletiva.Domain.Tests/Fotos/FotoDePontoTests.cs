using ColetaSeletiva.Domain.Fotos;

namespace ColetaSeletiva.Domain.Tests.Fotos;

[TestClass]
public sealed class FotoDePontoTests
{
    private static readonly Guid Organizacao = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid Ponto = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");
    private static readonly Guid Autor = Guid.Parse("cccccccc-3333-3333-3333-333333333333");
    private static readonly Guid Administrador = Guid.Parse("dddddddd-4444-4444-4444-444444444444");
    private static readonly DateTimeOffset Agora = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    private const string Hash = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [TestMethod]
    public void Criar_pendente_nao_publica_e_registra_autor()
    {
        var foto = CriarFoto();

        Assert.AreEqual(EstadoDaFoto.Pendente, foto.Estado);
        Assert.IsFalse(foto.EstaPublica());
        Assert.AreEqual(Autor, foto.AutorUsuarioId);
        Assert.AreEqual("image/jpeg", foto.TipoConteudo);
        Assert.AreEqual(Hash, foto.Hash);
        Assert.IsNull(foto.DecididoEmUtc);
        Assert.IsNull(foto.DecididoPorUsuarioId);
    }

    [TestMethod]
    public void Aprovacao_publica_a_foto()
    {
        var foto = CriarFoto();

        foto.Aprovar(Administrador, Agora.AddMinutes(5));

        Assert.AreEqual(EstadoDaFoto.Aprovada, foto.Estado);
        Assert.IsTrue(foto.EstaPublica());
        Assert.AreEqual(Administrador, foto.DecididoPorUsuarioId);
        Assert.AreEqual(Agora.AddMinutes(5), foto.DecididoEmUtc);
    }

    [TestMethod]
    public void Rejeicao_exige_motivo()
    {
        var foto = CriarFoto();

        Assert.ThrowsExactly<ArgumentException>(
            () => foto.Rejeitar("   ", Administrador, Agora));

        Assert.AreEqual(EstadoDaFoto.Pendente, foto.Estado);
    }

    [TestMethod]
    public void Rejeicao_marca_a_foto_e_preserva_o_motivo()
    {
        var foto = CriarFoto();

        foto.Rejeitar(" Imagem desfocada ", Administrador, Agora);

        Assert.AreEqual(EstadoDaFoto.Rejeitada, foto.Estado);
        Assert.IsFalse(foto.EstaPublica());
        Assert.AreEqual("Imagem desfocada", foto.Motivo);
    }

    [TestMethod]
    public void Foto_rejeitada_nao_pode_ser_aprovada()
    {
        var foto = CriarFoto();
        foto.Rejeitar("Conteúdo inadequado", Administrador, Agora);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => foto.Aprovar(Administrador, Agora));
    }

    [TestMethod]
    public void Remocao_logica_tira_a_foto_do_publico_e_exige_motivo()
    {
        var foto = CriarFoto();
        foto.Aprovar(Administrador, Agora);

        Assert.ThrowsExactly<ArgumentException>(
            () => foto.Remover(" ", Administrador, Agora));

        foto.Remover("Denúncia procedente", Administrador, Agora);

        Assert.AreEqual(EstadoDaFoto.Removida, foto.Estado);
        Assert.IsFalse(foto.EstaPublica());
        Assert.AreEqual("Denúncia procedente", foto.Motivo);
    }

    [TestMethod]
    public void Foto_pendente_nao_pode_ser_removida()
    {
        var foto = CriarFoto();

        Assert.ThrowsExactly<InvalidOperationException>(
            () => foto.Remover("Motivo", Administrador, Agora));
    }

    [TestMethod]
    public void Foto_removida_nao_pode_ser_removida_de_novo()
    {
        var foto = CriarFoto();
        foto.Aprovar(Administrador, Agora);
        foto.Remover("Motivo", Administrador, Agora);

        Assert.ThrowsExactly<InvalidOperationException>(
            () => foto.Remover("Outro motivo", Administrador, Agora));
    }

    private static FotoDePonto CriarFoto()
    {
        return FotoDePonto.CriarPendente(
            Organizacao,
            Ponto,
            "0123456789abcdef0123456789abcdef.jpg",
            "image/jpeg",
            1024,
            800,
            600,
            Hash,
            Autor,
            Agora);
    }
}

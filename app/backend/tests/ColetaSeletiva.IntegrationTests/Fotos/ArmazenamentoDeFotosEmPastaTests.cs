using System.Text;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Infrastructure.Fotos;

namespace ColetaSeletiva.IntegrationTests.Fotos;

[TestClass]
public sealed class ArmazenamentoDeFotosEmPastaTests
{
    private string _pasta = string.Empty;

    [TestInitialize]
    public void Preparar()
    {
        _pasta = Path.Combine(Path.GetTempPath(), $"fotos-{Guid.NewGuid():N}");
    }

    [TestCleanup]
    public void Limpar()
    {
        if (Directory.Exists(_pasta))
        {
            Directory.Delete(_pasta, recursive: true);
        }
    }

    [TestMethod]
    public async Task Salva_com_nome_opaco_gerado_pelo_servidor()
    {
        var armazenamento = new ArmazenamentoDeFotosEmPasta(new OpcoesDeFotos { Pasta = _pasta });
        var conteudo = Encoding.UTF8.GetBytes("imagem normalizada");

        var nome = await armazenamento.SalvarAsync(conteudo, ".jpg");

        Assert.AreEqual(36, nome.Length);
        StringAssert.EndsWith(nome, ".jpg");
        Assert.IsTrue(nome[..32].All(char.IsAsciiHexDigitLower));
        Assert.IsTrue(File.Exists(Path.Combine(_pasta, nome)));

        await using var lido = await armazenamento.AbrirAsync(nome);
        Assert.IsNotNull(lido);

        using var memoria = new MemoryStream();
        await lido.CopyToAsync(memoria);
        CollectionAssert.AreEqual(conteudo, memoria.ToArray());
    }

    [TestMethod]
    public async Task Extensao_nao_permitida_e_recusada()
    {
        var armazenamento = new ArmazenamentoDeFotosEmPasta(new OpcoesDeFotos { Pasta = _pasta });

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => armazenamento.SalvarAsync([1, 2, 3], ".gif"));
    }

    [TestMethod]
    public async Task Caminho_manipulado_e_recusado_sem_sair_da_pasta()
    {
        var armazenamento = new ArmazenamentoDeFotosEmPasta(new OpcoesDeFotos { Pasta = _pasta });
        var segredo = Path.Combine(Path.GetTempPath(), $"segredo-{Guid.NewGuid():N}.jpg");
        await File.WriteAllBytesAsync(segredo, [1, 2, 3]);

        try
        {
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => armazenamento.AbrirAsync($"../{Path.GetFileName(segredo)}"));
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => armazenamento.RemoverAsync("../segredo.jpg"));
            await Assert.ThrowsExactlyAsync<ArgumentException>(
                () => armazenamento.AbrirAsync("../../etc/passwd"));
        }
        finally
        {
            File.Delete(segredo);
        }
    }

    [TestMethod]
    public async Task Remocao_apaga_o_arquivo_e_abrir_inexistente_retorna_nulo()
    {
        var armazenamento = new ArmazenamentoDeFotosEmPasta(new OpcoesDeFotos { Pasta = _pasta });
        var nome = await armazenamento.SalvarAsync([1, 2, 3], ".png");

        await armazenamento.RemoverAsync(nome);
        await armazenamento.RemoverAsync(nome);

        Assert.IsFalse(File.Exists(Path.Combine(_pasta, nome)));
        Assert.IsNull(await armazenamento.AbrirAsync(nome));
    }
}

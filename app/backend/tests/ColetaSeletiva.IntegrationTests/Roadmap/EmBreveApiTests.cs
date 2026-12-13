using System.Net;
using System.Text.Json;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.IntegrationTests.Roadmap;

/// <summary>
/// Depois da F10 não restam módulos em breve: o índice continua público e vazio, e os
/// detalhes antes anunciados respondem 404 (RF-24–RF-27; DT-36–DT-39).
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class EmBreveApiTests
{
    private const string NomeBanco = "ColetaSeletivaEmBreveApiTests";
    private const string ModuloDesconhecido = "modulo-fora-do-catalogo";

    private static ApiDeTeste _fabrica = null!;
    private static string _conexao = null!;

    [ClassInitialize]
    public static void Inicializar(TestContext _)
    {
        InicializarAsync().GetAwaiter().GetResult();
    }

    [ClassCleanup]
    public static void Limpar()
    {
        LimparAsync().GetAwaiter().GetResult();
    }

    [TestMethod]
    public async Task Indice_publico_fica_vazio_apos_a_F10()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/v1/em-breve");

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        Assert.AreEqual(0, corpo.RootElement.GetArrayLength());
    }

    [TestMethod]
    public async Task Modulo_entregue_e_modulo_desconhecido_respondem_404_sem_ecoar_a_entrada()
    {
        using var cliente = _fabrica.CreateClient();

        foreach (var caminho in new[]
        {
            "/api/v1/em-breve/transparencia-impacto",
            $"/api/v1/em-breve/{ModuloDesconhecido}",
        })
        {
            var resposta = await cliente.GetAsync(caminho);
            var texto = await resposta.Content.ReadAsStringAsync();

            Assert.AreEqual(HttpStatusCode.NotFound, resposta.StatusCode, texto);
            using var corpo = JsonDocument.Parse(texto);
            Assert.AreEqual("nao_encontrado", corpo.RootElement.GetProperty("code").GetString());
            Assert.IsFalse(corpo.RootElement.TryGetProperty("modulo", out _));
            Assert.IsFalse(
                texto.Contains(ModuloDesconhecido, StringComparison.OrdinalIgnoreCase));
        }
    }

    [TestMethod]
    public async Task Contrato_openapi_preserva_indice_e_resposta_404()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/openapi/v1.json");

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        var contrato = await resposta.Content.ReadAsStringAsync();
        StringAssert.Contains(contrato, "/api/v1/em-breve");
        StringAssert.Contains(contrato, "/api/v1/em-breve/{modulo}");
        Assert.IsTrue(contrato.Contains("\"404\"", StringComparison.Ordinal));
    }

    private static async Task InicializarAsync()
    {
        _conexao = await SqlServerTestDatabase.ObterConnectionStringAsync(NomeBanco);

        await using (var contexto = CriarContexto())
        {
            await contexto.Database.EnsureDeletedAsync();
            await contexto.Database.MigrateAsync();
        }

        _fabrica = new ApiDeTeste(
            _conexao,
            new Dictionary<string, string?>
            {
                ["LimitesDeTaxa:ConsultaPublica:PermitLimit"] = "1000",
            });
        _ = _fabrica.Services;
    }

    private static async Task LimparAsync()
    {
        await using var contexto = CriarContexto();
        await contexto.Database.EnsureDeletedAsync();
        _fabrica.Dispose();
    }

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var opcoes = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_conexao, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;

        return new ColetaSeletivaDbContext(opcoes, new ColetaSeletiva.Infrastructure.Tenancy.TenantContext());
    }
}

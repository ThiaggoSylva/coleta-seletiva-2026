using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Impacto;

/// <summary>
/// F10 — CA-08, CA-09 e CA-10: estimativa com fonte e versão, fator imutável, ajuste que
/// corrige a estimativa, verificação com motivo e auditoria, selo e prioridade, e ausência
/// de dados pessoais para o Administrador da plataforma.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class ImpactoEVerificacaoApiTests
{
    private const string NomeBanco = "ColetaSeletivaImpactoEVerificacaoApiTests";
    private const string Senha = "SenhaForte!123";
    private const string EmailPlataforma = "plataforma@example.org";
    private const string EmailAdmin = "admin.org@example.org";

    private static ApiDeTeste _fabrica = null!;
    private static string _connectionString = null!;
    private static Guid _organizacaoAId;
    private static Guid _organizacaoBId;
    private static Guid _tipoComFatorId;
    private static Guid _tipoSemFatorId;
    private static Guid _operadorId;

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
    public async Task Estimativa_usa_o_fator_vigente_e_exibe_fonte_e_versao()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, EmailAdmin);

        var relatorio = await ObterAsync(
            cliente,
            "/api/v1/organizacao/impacto?de=2026-06-01&ate=2026-06-30",
            tokenAdmin);

        Assert.AreEqual(HttpStatusCode.OK, relatorio.StatusCode, await relatorio.Content.ReadAsStringAsync());
        using var corpo = JsonDocument.Parse(await relatorio.Content.ReadAsStringAsync());
        var item = corpo.RootElement.GetProperty("itens")[0];
        Assert.AreEqual(15.000m, item.GetProperty("impacto").GetDecimal());
        Assert.AreEqual(1.5m, item.GetProperty("fator").GetDecimal());
        Assert.AreEqual(1, item.GetProperty("versao").GetInt32());
        Assert.AreEqual("Fonte de teste", item.GetProperty("fonte").GetString());
        Assert.IsTrue(
            corpo.RootElement.GetProperty("aviso").GetString()!.Contains("Estimativa", StringComparison.Ordinal));
        Assert.AreEqual(
            "kgCO2e/kg",
            corpo.RootElement.GetProperty("totais")[0].GetProperty("unidade").GetString());
    }

    [TestMethod]
    public async Task Ajuste_corrige_a_estimativa_e_novo_fator_nao_reescreve_o_passado()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, EmailAdmin);

        var antes = await ObterAsync(
            cliente,
            "/api/v1/organizacao/impacto?de=2026-08-01&ate=2026-08-31",
            tokenAdmin);
        using var corpoAntes = JsonDocument.Parse(await antes.Content.ReadAsStringAsync());
        var impactoAntes = corpoAntes.RootElement.GetProperty("itens")[0].GetProperty("impacto").GetDecimal();
        Assert.AreEqual(7.500m, impactoAntes);

        // Ajuste negativo de 2 kg no mesmo período reduz a estimativa em 3 kgCO2e.
        await InserirVolumeAsync(_organizacaoAId, _tipoComFatorId, -2m, new DateOnly(2026, 8, 20));

        var depois = await ObterAsync(
            cliente,
            "/api/v1/organizacao/impacto?de=2026-08-01&ate=2026-08-31",
            tokenAdmin);
        using var corpoDepois = JsonDocument.Parse(await depois.Content.ReadAsStringAsync());
        Assert.AreEqual(
            4.500m,
            corpoDepois.RootElement.GetProperty("itens")[0].GetProperty("impacto").GetDecimal());

        // Nova versão do fator a partir de setembro não muda o que já foi estimado em junho.
        var tokenPlataforma = await EntrarAsync(cliente, EmailPlataforma);
        var novo = await CriarFatorAsync(
            cliente,
            tokenPlataforma,
            _tipoComFatorId,
            2m,
            "kgCO2e/kg",
            "Fonte de teste",
            9,
            "2026-09-01");
        Assert.AreEqual(HttpStatusCode.Created, novo.StatusCode, await novo.Content.ReadAsStringAsync());

        var junho = await ObterAsync(
            cliente,
            "/api/v1/organizacao/impacto?de=2026-06-01&ate=2026-06-30",
            tokenAdmin);
        using var corpoJunho = JsonDocument.Parse(await junho.Content.ReadAsStringAsync());
        Assert.AreEqual(
            15.000m,
            corpoJunho.RootElement.GetProperty("itens")[0].GetProperty("impacto").GetDecimal());
    }

    [TestMethod]
    public async Task Tipo_sem_fator_nao_gera_estimativa()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, EmailAdmin);

        var resposta = await ObterAsync(
            cliente,
            "/api/v1/organizacao/impacto?de=2026-05-01&ate=2026-05-31",
            tokenAdmin);

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        Assert.AreEqual(0, corpo.RootElement.GetProperty("itens").GetArrayLength());
        var semFator = corpo.RootElement.GetProperty("tiposSemFator").EnumerateArray()
            .Select(item => item.GetString())
            .ToList();
        Assert.IsTrue(semFator.Count >= 1);
        Assert.IsTrue(semFator.All(nome => !string.IsNullOrWhiteSpace(nome)));
    }

    [TestMethod]
    public async Task Transparencia_publica_so_aparece_quando_a_organizacao_habilita()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, EmailAdmin);

        var habilita = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            "/api/v1/organizacao/transparencia",
            tokenAdmin,
            new { impactoPublico = true });
        Assert.AreEqual(HttpStatusCode.OK, habilita.StatusCode, await habilita.Content.ReadAsStringAsync());

        var publica = await cliente.GetAsync(
            $"/api/v1/publico/organizacoes/{_organizacaoAId}/transparencia?de=2026-06-01&ate=2026-06-30");
        Assert.AreEqual(HttpStatusCode.OK, publica.StatusCode);
        var texto = await publica.Content.ReadAsStringAsync();
        using var corpo = JsonDocument.Parse(texto);
        Assert.AreEqual("Cooperativa Impacto", corpo.RootElement.GetProperty("nome").GetString());
        Assert.AreEqual(
            15.000m,
            corpo.RootElement.GetProperty("impacto").GetProperty("itens")[0].GetProperty("impacto").GetDecimal());
        Assert.IsFalse(texto.Contains("email", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(texto.Contains("telefone", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(texto.Contains("cidad", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task Verificacao_exige_motivo_para_rejeitar_e_audita_a_decisao()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenPlataforma = await EntrarAsync(cliente, EmailPlataforma);

        var inicia = await DecidirAsync(
            cliente,
            tokenPlataforma,
            _organizacaoBId,
            "EmAnalise",
            null);
        Assert.AreEqual(HttpStatusCode.OK, inicia.StatusCode, await inicia.Content.ReadAsStringAsync());

        var semMotivo = await DecidirAsync(
            cliente,
            tokenPlataforma,
            _organizacaoBId,
            "Rejeitada",
            null);
        Assert.AreEqual(HttpStatusCode.BadRequest, semMotivo.StatusCode);

        var rejeita = await DecidirAsync(
            cliente,
            tokenPlataforma,
            _organizacaoBId,
            "Rejeitada",
            "Documentos incompletos");
        Assert.AreEqual(HttpStatusCode.OK, rejeita.StatusCode, await rejeita.Content.ReadAsStringAsync());

        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();
        var auditoria = await banco.Auditorias
            .IgnoreQueryFilters()
            .Where(item => item.OrganizacaoId == _organizacaoBId
                && item.Acao == "plataforma.organizacao.verificacao.alterada")
            .OrderByDescending(item => item.OcorridoEmUtc)
            .FirstOrDefaultAsync();

        Assert.IsNotNull(auditoria);
        Assert.IsTrue(auditoria.CamposAlterados!.Contains("Documentos incompletos", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Organizacao_verificada_ganha_selo_e_vem_antes_na_consulta_publica()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenPlataforma = await EntrarAsync(cliente, EmailPlataforma);

        foreach (var estado in new[] { "EmAnalise", "Verificada" })
        {
            var resposta = await DecidirAsync(
                cliente,
                tokenPlataforma,
                _organizacaoAId,
                estado,
                null);
            Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, await resposta.Content.ReadAsStringAsync());
        }

        var lista = await cliente.GetAsync("/api/v1/publico/organizacoes");
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode);
        using var corpo = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        var itens = corpo.RootElement.EnumerateArray().ToList();
        Assert.AreEqual("Cooperativa Impacto", itens[0].GetProperty("nome").GetString());
        Assert.IsTrue(itens[0].GetProperty("verificada").GetBoolean());
    }

    [TestMethod]
    public async Task Administrador_da_organizacao_nao_acessa_a_plataforma()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, EmailAdmin);

        var resposta = await ObterAsync(cliente, "/api/v1/plataforma/organizacoes", tokenAdmin);
        Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [TestMethod]
    public async Task Lista_da_plataforma_nao_expoe_dados_pessoais()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenPlataforma = await EntrarAsync(cliente, EmailPlataforma);

        var resposta = await ObterAsync(cliente, "/api/v1/plataforma/organizacoes", tokenPlataforma);
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.IsFalse(texto.Contains("email", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(texto.Contains("telefone", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(texto.Contains("cidad", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task InicializarAsync()
    {
        _connectionString = await SqlServerTestDatabase.ObterConnectionStringAsync(NomeBanco);

        await using (var contexto = CriarContexto())
        {
            await contexto.Database.EnsureDeletedAsync();
            await contexto.Database.MigrateAsync();
        }

        _fabrica = new ApiDeTeste(
            _connectionString,
            new Dictionary<string, string?>
            {
                ["LimitesDeTaxa:ConsultaPublica:PermitLimit"] = "1000",
                ["LimitesDeTaxa:ConsultaPublica:WindowSeconds"] = "60",
                ["LimitesDeTaxa:Login:PermitLimit"] = "1000",
                ["LimitesDeTaxa:Login:WindowSeconds"] = "60",
            });

        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var papeis = escopo.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        await PapelSeeder.GarantirPapeisAsync(papeis);
        var usuarios = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var banco = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();

        var tipos = await banco.TiposResiduo
            .AsNoTracking()
            .OrderBy(tipo => tipo.Codigo)
            .Take(2)
            .ToListAsync();
        _tipoComFatorId = tipos[0].Id;
        _tipoSemFatorId = tipos[1].Id;

        var organizacaoA = Organizacao.Criar(
            "Cooperativa Impacto",
            TipoOrganizacao.Cooperativa,
            DateTimeOffset.UtcNow);
        organizacaoA.DefinirPublicacao(true, DateTimeOffset.UtcNow);
        var organizacaoB = Organizacao.Criar(
            "Associação Sem Selo",
            TipoOrganizacao.Associacao,
            DateTimeOffset.UtcNow);
        organizacaoB.DefinirPublicacao(true, DateTimeOffset.UtcNow);

        banco.Organizacoes.AddRange(organizacaoA, organizacaoB);
        await banco.SaveChangesAsync();

        _organizacaoAId = organizacaoA.Id;
        _organizacaoBId = organizacaoB.Id;

        var fator = Domain.Impacto.FatorDeImpacto.Criar(
            _tipoComFatorId,
            1.5m,
            "kgCO2e/kg",
            "Fonte de teste",
            1,
            new DateOnly(2026, 1, 1),
            null,
            DateTimeOffset.UtcNow);
        banco.FatoresDeImpacto.Add(fator);
        await banco.SaveChangesAsync();

        var plataforma = new Usuario
        {
            Email = EmailPlataforma,
            UserName = EmailPlataforma,
            Nome = "Administrador da plataforma",
            EmailConfirmed = true,
            Ativo = true,
            OrganizacaoId = null,
            CriadoEmUtc = DateTimeOffset.UtcNow,
            AtualizadoEmUtc = DateTimeOffset.UtcNow,
        };
        Assert.IsTrue((await usuarios.CreateAsync(plataforma, Senha)).Succeeded);
        Assert.IsTrue((await usuarios.AddToRoleAsync(plataforma, Papeis.AdministradorDaPlataforma)).Succeeded);
        _operadorId = plataforma.Id;

        var admin = new Usuario
        {
            Email = EmailAdmin,
            UserName = EmailAdmin,
            Nome = "Administrador da organização",
            EmailConfirmed = true,
            Ativo = true,
            OrganizacaoId = organizacaoA.Id,
            CriadoEmUtc = DateTimeOffset.UtcNow,
            AtualizadoEmUtc = DateTimeOffset.UtcNow,
        };
        Assert.IsTrue((await usuarios.CreateAsync(admin, Senha)).Succeeded);
        Assert.IsTrue((await usuarios.AddToRoleAsync(admin, Papeis.Administrador)).Succeeded);

        await InserirVolumeAsync(_organizacaoAId, _tipoSemFatorId, 5m, new DateOnly(2026, 5, 10));
        await InserirVolumeAsync(_organizacaoAId, _tipoComFatorId, 10m, new DateOnly(2026, 6, 10));
        await InserirVolumeAsync(_organizacaoAId, _tipoComFatorId, 2m, new DateOnly(2026, 7, 10));
        await InserirVolumeAsync(_organizacaoAId, _tipoComFatorId, 5m, new DateOnly(2026, 8, 10));
    }

    private static async Task LimparAsync()
    {
        if (_fabrica is not null)
        {
            await _fabrica.DisposeAsync();
        }
    }

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var opcoes = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_connectionString, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;

        return new ColetaSeletivaDbContext(opcoes, new ContextoNulo());
    }

    private static async Task InserirVolumeAsync(
        Guid organizacaoId,
        Guid tipoResiduoId,
        decimal quantidade,
        DateOnly dataLocal)
    {
        await using var contexto = CriarContexto();
        await contexto.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO RegistroVolume
                (Id, OrganizacaoId, TipoResiduoId, Quantidade, Origem, SolicitacaoId, PontoId,
                 CidadaoId, RegistroOriginalId, OperadorUsuarioId, OperadorNome, OcorridoEmUtc,
                 DataLocal, Motivo, CriadoEmUtc)
            VALUES
                ({Guid.NewGuid()}, {organizacaoId}, {tipoResiduoId}, {quantidade}, {"Retirada"},
                 {null}, {null}, {null}, {null}, {_operadorId}, {"Operador de teste"},
                 {DateTimeOffset.UtcNow}, {dataLocal}, {null}, {DateTimeOffset.UtcNow})
            """);
    }

    private static async Task<HttpResponseMessage> CriarFatorAsync(
        HttpClient cliente,
        string token,
        Guid tipoResiduoId,
        decimal valor,
        string unidade,
        string fonte,
        int versao,
        string vigenteDe)
    {
        return await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/plataforma/fatores-impacto",
            token,
            new
            {
                tipoResiduoId,
                valor,
                unidade,
                fonte,
                versao,
                vigenteDe,
                vigenteAte = (string?)null,
            });
    }

    private static Task<HttpResponseMessage> DecidirAsync(
        HttpClient cliente,
        string token,
        Guid organizacaoId,
        string estado,
        string? motivo) =>
        EnviarAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/plataforma/organizacoes/{organizacaoId}/verificacao",
            token,
            new { estado, motivo });

    private static async Task<HttpResponseMessage> EnviarAsync(
        HttpClient cliente,
        HttpMethod metodo,
        string caminho,
        string token,
        object corpo)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho)
        {
            Content = JsonContent.Create(corpo),
        };
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        requisicao.Headers.Add("X-Correlation-Id", Guid.NewGuid().ToString());

        return await cliente.SendAsync(requisicao);
    }

    private static async Task<HttpResponseMessage> ObterAsync(
        HttpClient cliente,
        string caminho,
        string token)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, caminho);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await cliente.SendAsync(requisicao);
    }

    private static async Task<string> EntrarAsync(HttpClient cliente, string email)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = email, senha = Senha });

        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, corpo);

        using var documento = JsonDocument.Parse(corpo);
        return documento.RootElement.GetProperty("tokenDeAcesso").GetString()!;
    }

    private sealed class ContextoNulo : ITenantContext
    {
        public bool Autenticado => false;

        public bool EscopoValido => false;

        public bool EhCidadao => false;

        public Guid? UsuarioId => null;

        public Guid? OrganizacaoId => null;
    }
}

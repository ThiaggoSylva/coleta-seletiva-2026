using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ColetaSeletiva.Application.Acesso.Coletores;
using ColetaSeletiva.Application.Acesso.RegistroDeCidadao;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Tenancy;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Coletor;

/// <summary>
/// Isolamento do coletor às próprias rotas e à própria organização (RNF-06;
/// CA-10) e ausência de dados pessoais além do necessário à rota (RNF-02; RNF-05).
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class IsolamentoDoColetorApiTests
{
    private const string NomeBanco = "ColetaSeletivaIsolamentoColetorApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;

    private static readonly DateTimeOffset Agora =
        new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    private static ApiDeTeste _fabrica = null!;
    private static string _conexao = null!;
    private static Guid _tipoResiduoId;

    private static OrganizacaoDeTeste _orgA = null!;
    private static OrganizacaoDeTeste _orgB = null!;
    private static Guid _rotaDaOrgA;
    private static Guid _rotaDoOutroColetor;
    private static Guid _rotaDaOrgB;
    private static string _emailColetorA = null!;
    private static string _emailOutroColetor = null!;
    private static string _emailColetorB = null!;
    private static string _emailCidadaoA = null!;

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
    public async Task Coletor_lista_apenas_as_proprias_rotas_da_organizacao()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailColetorA);

        var resposta = await EnviarAsync(cliente, HttpMethod.Get, "/api/v1/coletor/rotas", token);
        AssertStatus(HttpStatusCode.OK, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var ids = corpo.RootElement
            .EnumerateArray()
            .Select(rota => rota.GetProperty("id").GetGuid())
            .ToList();

        CollectionAssert.Contains(ids, _rotaDaOrgA);
        CollectionAssert.DoesNotContain(ids, _rotaDoOutroColetor);
        CollectionAssert.DoesNotContain(ids, _rotaDaOrgB);
    }

    [TestMethod]
    public async Task Rota_de_outro_coletor_responde_404_sem_dados()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailColetorA);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            $"/api/v1/coletor/rotas/{_rotaDoOutroColetor}",
            token);

        await AssertarNaoEncontradaSemDadosAsync(resposta);
    }

    [TestMethod]
    public async Task Rota_de_outra_organizacao_responde_404_sem_dados()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailColetorA);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            $"/api/v1/coletor/rotas/{_rotaDaOrgB}",
            token);

        await AssertarNaoEncontradaSemDadosAsync(resposta);
    }

    [TestMethod]
    public async Task Rota_do_coletor_traz_apenas_os_campos_previstos()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailColetorA);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            $"/api/v1/coletor/rotas/{_rotaDaOrgA}",
            token);
        AssertStatus(HttpStatusCode.OK, resposta);

        var texto = await resposta.Content.ReadAsStringAsync();
        using var corpo = JsonDocument.Parse(texto);
        var raiz = corpo.RootElement;

        CollectionAssert.AreEquivalent(
            new[]
            {
                "id",
                "data",
                "periodo",
                "coletorUsuarioId",
                "estado",
                "versao",
                "criadoEmUtc",
                "atualizadoEmUtc",
                "itens",
            },
            raiz.EnumerateObject().Select(propriedade => propriedade.Name).ToList(),
            "A rota não pode expor campo novo ao coletor.");

        var item = raiz.GetProperty("itens")[0];
        CollectionAssert.AreEquivalent(
            new[]
            {
                "solicitacaoDeRetiradaId",
                "ordem",
                "origemDaOrdem",
                "ativa",
                "nomeCidadao",
                "telefoneCidadao",
                "municipioNome",
                "bairro",
                "rua",
                "numero",
            },
            item.EnumerateObject().Select(propriedade => propriedade.Name).ToList(),
            "O item da rota não pode expor dado pessoal além do necessário.");

        Assert.IsFalse(
            texto.Contains(_emailCidadaoA, StringComparison.OrdinalIgnoreCase),
            "O download da rota não pode conter o e-mail do cidadão.");
    }

    [TestMethod]
    public async Task Sincronizacao_com_rota_de_outro_coletor_vira_conflito_sem_volume()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailColetorA);
        var solicitacao = await CriarRetiradaAsync(_orgA, _emailCidadaoA);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/coletor/sincronizacoes",
            token,
            new
            {
                execucoes = new[]
                {
                    new
                    {
                        chaveSincronizacao = Guid.NewGuid(),
                        rotaId = _rotaDoOutroColetor,
                        versaoDaRota = "AAAAAAAAB9E=",
                        solicitacaoDeRetiradaId = solicitacao,
                        quantidades = new[] { new { tipoResiduoId = _tipoResiduoId, quantidade = 1m } },
                        instanteLocal = Agora.ToString("O", CultureInfo.InvariantCulture),
                    },
                },
            });

        AssertStatus((HttpStatusCode)207, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var resultado = corpo.RootElement.GetProperty("resultados")[0];
        Assert.AreEqual("conflito", resultado.GetProperty("situacao").GetString());

        await using var verificacao = CriarContexto();
        Assert.AreEqual(
            0,
            await verificacao.RegistrosDeVolume.CountAsync(
                volume => volume.SolicitacaoId == solicitacao));
    }

    [TestMethod]
    public async Task Equipe_nao_acessa_as_rotas_do_coletor()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _orgA.EmailAdmin);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            $"/api/v1/coletor/rotas/{_rotaDaOrgA}",
            token);

        Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    private static async Task AssertarNaoEncontradaSemDadosAsync(HttpResponseMessage resposta)
    {
        Assert.AreEqual(HttpStatusCode.NotFound, resposta.StatusCode);

        var texto = await resposta.Content.ReadAsStringAsync();
        Assert.IsFalse(texto.Contains("\"itens\"", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(texto.Contains("\"nomeCidadao\"", StringComparison.OrdinalIgnoreCase));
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
                ["LimitesDeTaxa:Login:PermitLimit"] = "1000",
                ["LimitesDeTaxa:Refresh:PermitLimit"] = "1000",
                ["LimitesDeTaxa:Cadastro:PermitLimit"] = "1000",
            });
        _ = _fabrica.Services;

        await using (var contexto = CriarContexto())
        {
            _tipoResiduoId = await contexto.TiposResiduo
                .AsNoTracking()
                .OrderBy(tipo => tipo.Codigo)
                .Select(tipo => tipo.Id)
                .FirstAsync();
        }

        _orgA = await CriarOrganizacaoAsync("A");
        _orgB = await CriarOrganizacaoAsync("B");
        _emailColetorA = _orgA.EmailColetor;
        _emailColetorB = _orgB.EmailColetor;

        var data = HojeLocal().AddDays(3);

        _emailCidadaoA = await CriarCidadaoAsync("A");
        var emailCidadaoB = await CriarCidadaoAsync("B");

        var outroColetorA = await CriarColetorAsync(_orgA, "Outro");
        _emailOutroColetor = outroColetorA.Email;

        var retiradaA = await CriarRetiradaAsync(_orgA, _emailCidadaoA, data);
        var retiradaOutro = await CriarRetiradaAsync(_orgA, _emailCidadaoA, data.AddDays(1));
        var retiradaB = await CriarRetiradaAsync(_orgB, emailCidadaoB, data);

        _rotaDaOrgA = await MontarRotaAsync(_orgA, retiradaA, data, _orgA.ColetorId);
        _rotaDoOutroColetor = await MontarRotaAsync(
            _orgA,
            retiradaOutro,
            data.AddDays(1),
            outroColetorA.Id);
        _rotaDaOrgB = await MontarRotaAsync(_orgB, retiradaB, data, _orgB.ColetorId);
    }

    private static async Task<OrganizacaoDeTeste> CriarOrganizacaoAsync(string sufixo)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var registrar = escopo.ServiceProvider.GetRequiredService<RegistrarOrganizacaoHandler>();
        var coletores = escopo.ServiceProvider.GetRequiredService<IGerenciamentoDeColetores>();

        var unico = Guid.NewGuid().ToString("N");
        var emailAdmin = $"admin.iso.{sufixo}.{unico}@example.org";

        var organizacao = await registrar.ExecutarAsync(
            new RegistroDeOrganizacaoEntrada(
                NomeOrganizacao: $"Cooperativa Iso {sufixo} {unico}",
                Tipo: TipoOrganizacao.Cooperativa,
                Usuario: emailAdmin,
                Email: emailAdmin,
                Senha: Senha),
            Guid.NewGuid());
        AssertarSucesso(organizacao.Errors, "registro da organização");

        var coletor = await coletores.CriarAsync(
            organizacao.Value.OrganizacaoId,
            new CriarColetorEntrada(
                Nome: $"Coletor {sufixo}",
                Usuario: $"coletor.iso.{sufixo}.{unico}",
                Email: $"coletor.iso.{sufixo}.{unico}@example.org",
                Senha: Senha),
            CancellationToken.None);
        AssertarSucesso(coletor.Errors, "criação do coletor");

        await using var contexto = CriarContexto();
        await contexto.Usuarios
            .Where(usuario => usuario.Email == coletor.Value.Email)
            .ExecuteUpdateAsync(atualizacao =>
                atualizacao.SetProperty(usuario => usuario.TrocaSenhaPendente, false));

        var vinculo = OrganizacaoTipo.Criar(
            _tipoResiduoId,
            aceitaRetiradaDomiciliar: true,
            DateTimeOffset.UtcNow);
        ((IEntidadeDaOrganizacao)vinculo).OrganizacaoId = organizacao.Value.OrganizacaoId;
        contexto.OrganizacaoTipos.Add(vinculo);
        await contexto.SaveChangesAsync();

        return new OrganizacaoDeTeste(
            organizacao.Value.OrganizacaoId,
            organizacao.Value.AdministradorId,
            emailAdmin,
            coletor.Value.Id,
            coletor.Value.Email);
    }

    private static async Task<string> CriarCidadaoAsync(string sufixo)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var registrar = escopo.ServiceProvider.GetRequiredService<RegistrarCidadaoHandler>();

        var unico = Guid.NewGuid().ToString("N");
        var email = $"cidadao.iso.{sufixo}.{unico}@example.org";

        var cidadao = await registrar.ExecutarAsync(
            new RegistroDeCidadaoEntrada(
                Nome: $"Cidadão Iso {sufixo}",
                Email: email,
                Telefone: "(62) 99999-0000",
                Senha: Senha),
            Guid.NewGuid());
        AssertarSucesso(cidadao.Errors, "registro do cidadão");

        return email;
    }

    private static async Task<ColetorDeTeste> CriarColetorAsync(
        OrganizacaoDeTeste organizacao,
        string sufixo)
    {
        await using var escopo = _fabrica.Services.CreateAsyncScope();
        var coletores = escopo.ServiceProvider.GetRequiredService<IGerenciamentoDeColetores>();

        var unico = Guid.NewGuid().ToString("N");
        var email = $"coletor.iso.{sufixo}.{unico}@example.org";

        var coletor = await coletores.CriarAsync(
            organizacao.OrganizacaoId,
            new CriarColetorEntrada(
                Nome: $"Coletor {sufixo}",
                Usuario: $"coletor.iso.{sufixo}.{unico}",
                Email: email,
                Senha: Senha),
            CancellationToken.None);
        AssertarSucesso(coletor.Errors, "criação do coletor");

        await using var contexto = CriarContexto();
        await contexto.Usuarios
            .Where(usuario => usuario.Email == email)
            .ExecuteUpdateAsync(atualizacao =>
                atualizacao.SetProperty(usuario => usuario.TrocaSenhaPendente, false));

        return new ColetorDeTeste(coletor.Value.Id, email);
    }

    private static async Task<Guid> CriarRetiradaAsync(
        OrganizacaoDeTeste organizacao,
        string emailCidadao,
        DateOnly? data = null)
    {
        await using var contexto = CriarContexto();
        var cidadaoId = await contexto.Usuarios
            .Where(usuario => usuario.Email == emailCidadao)
            .Select(usuario => usuario.Id)
            .SingleAsync();

        var solicitacao = SolicitacaoDeRetirada.Criar(
            organizacao.OrganizacaoId,
            cidadaoId,
            "Cidadão Iso",
            "(62) 99999-0000",
            "GO",
            MunicipioGoiania,
            "Goiânia",
            "Setor Bueno",
            "Rua das Flores",
            "123",
            null,
            "74000000",
            null,
            null,
            data ?? HojeLocal().AddDays(3),
            PeriodoDeRetirada.Manha,
            [(_tipoResiduoId, 1m)],
            organizacao.AdminId,
            Agora);

        solicitacao.Agendar(organizacao.AdminId, Agora);

        contexto.SolicitacoesDeRetirada.Add(solicitacao);
        await contexto.SaveChangesAsync();

        return solicitacao.Id;
    }

    private static async Task<Guid> MontarRotaAsync(
        OrganizacaoDeTeste organizacao,
        Guid retiradaId,
        DateOnly data,
        Guid coletorId)
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, organizacao.EmailAdmin);

        var montada = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/rotas",
            token,
            new
            {
                data = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                periodo = "Manha",
            });
        AssertStatus(HttpStatusCode.Created, montada);

        using var corpo = JsonDocument.Parse(await montada.Content.ReadAsStringAsync());
        var rota = corpo.RootElement.Clone();
        var rotaId = rota.GetProperty("id").GetGuid();
        var versao = rota.GetProperty("versao").GetString();

        var itens = rota.GetProperty("itens").EnumerateArray().ToList();
        Assert.AreEqual(1, itens.Count, "A rota de teste deve ter uma única retirada.");
        Assert.AreEqual(retiradaId, itens[0].GetProperty("solicitacaoDeRetiradaId").GetGuid());

        var atribuida = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{rotaId}/coletor",
            token,
            new { coletorUsuarioId = coletorId, versao });
        AssertStatus(HttpStatusCode.OK, atribuida);

        return rotaId;
    }

    private static async Task<HttpResponseMessage> EnviarAsync(
        HttpClient cliente,
        HttpMethod metodo,
        string caminho,
        string token,
        object? corpo = null)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (corpo is not null)
        {
            requisicao.Content = JsonContent.Create(corpo);
        }

        return await cliente.SendAsync(requisicao);
    }

    private static async Task<string> EntrarAsync(HttpClient cliente, string identificador)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador, senha = Senha });
        AssertStatus(HttpStatusCode.OK, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return corpo.RootElement.GetProperty("tokenDeAcesso").GetString()!;
    }

    private static DateOnly HojeLocal() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_conexao, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;

        return new ColetaSeletivaDbContext(options, new TenantContext());
    }

    private static async Task LimparAsync()
    {
        if (_fabrica is not null)
        {
            await _fabrica.DisposeAsync();
        }

        await using var contexto = CriarContexto();
        await contexto.Database.EnsureDeletedAsync();
    }

    private static void AssertStatus(HttpStatusCode esperado, HttpResponseMessage resposta)
    {
        var corpo = resposta.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        Assert.AreEqual(esperado, resposta.StatusCode, corpo);
    }

    private static void AssertarSucesso(
        IEnumerable<FluentResults.IError> erros,
        string contexto)
    {
        var lista = erros.Select(erro => erro.Message).ToList();
        Assert.AreEqual(0, lista.Count, $"{contexto}: {string.Join(" | ", lista)}");
    }

    private sealed record OrganizacaoDeTeste(
        Guid OrganizacaoId,
        Guid AdminId,
        string EmailAdmin,
        Guid ColetorId,
        string EmailColetor);

    private sealed record ColetorDeTeste(Guid Id, string Email);
}

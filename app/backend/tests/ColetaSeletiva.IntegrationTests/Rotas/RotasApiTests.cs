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

namespace ColetaSeletiva.IntegrationTests.Rotas;

/// <summary>
/// Montagem por janela, ordem sugerida, reordenação manual, atribuição de
/// coletor e transições de estado (RF-12; RF-13; RN-05; RN-06; CA-07).
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RotasApiTests
{
    private const string NomeBanco = "ColetaSeletivaRotasApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;

    private static readonly DateTimeOffset Agora =
        new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private static ApiDeTeste _fabrica = null!;
    private static string _conexao = null!;
    private static Guid _organizacaoAId;
    private static Guid _organizacaoBId;
    private static Guid _adminAId;
    private static Guid _adminBId;
    private static Guid _cidadaoAId;
    private static Guid _cidadaoBId;
    private static Guid _tipoResiduoId;
    private static Guid _coletorAId;
    private static string _emailAdminA = null!;
    private static string _emailAdminB = null!;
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
    public async Task Montagem_inclui_apenas_agendadas_da_janela_e_ordena_por_proximidade()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var data = HojeLocal().AddDays(4);

        var primeira = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);
        var segunda = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);
        var terceira = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);

        _ = await SemearRetiradaAsync(
            _organizacaoAId,
            _cidadaoAId,
            data,
            PeriodoDeRetirada.Manha,
            agendar: false);
        _ = await SemearRetiradaAsync(
            _organizacaoAId,
            _cidadaoAId,
            data,
            PeriodoDeRetirada.Tarde);
        _ = await SemearRetiradaAsync(
            _organizacaoAId,
            _cidadaoAId,
            data.AddDays(1),
            PeriodoDeRetirada.Manha);
        _ = await SemearRetiradaAsync(
            _organizacaoBId,
            _cidadaoBId,
            data,
            PeriodoDeRetirada.Manha);

        var ids = new[] { primeira, segunda, terceira }.OrderBy(id => id).ToArray();
        var coordenadasDaRota = new Dictionary<Guid, (double Latitude, double Longitude)>
        {
            [ids[0]] = (0d, 0d),
            [ids[1]] = (0d, 0.02d),
            [ids[2]] = (0d, 0.01d),
        };

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/rotas",
            tokenAdmin,
            new
            {
                data = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                periodo = "Manha",
                coordenadas = new object[]
                {
                    new { solicitacaoDeRetiradaId = ids[0], latitude = 0d, longitude = 0d },
                    new { solicitacaoDeRetiradaId = ids[1], latitude = 0d, longitude = 0.02d },
                    new { solicitacaoDeRetiradaId = ids[2], latitude = 0d, longitude = 0.01d },
                },
            });

        AssertStatus(HttpStatusCode.Created, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var raiz = corpo.RootElement;
        Assert.AreEqual("Planejada", raiz.GetProperty("estado").GetString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(raiz.GetProperty("versao").GetString()));

        var itens = raiz.GetProperty("itens").EnumerateArray().ToList();
        Assert.AreEqual(
            3,
            itens.Count,
            "Somente as retiradas Agendadas da organização, data e período entram na rota.");

        var ordem = itens
            .Select(item => item.GetProperty("solicitacaoDeRetiradaId").GetGuid())
            .ToList();
        CollectionAssert.AreEquivalent(
            ids,
            ordem,
            "Todos os itens elegíveis devem estar na rota.");
        CollectionAssert.AreEqual(
            new[] { 1, 2, 3 },
            itens.Select(item => item.GetProperty("ordem").GetInt32()).ToArray());
        Assert.IsTrue(
            itens.All(item => item.GetProperty("origemDaOrdem").GetString() == "Sugerida"));

        // A sugestão parte de um item com coordenadas e avança sempre para o
        // vizinho mais próximo ainda não visitado (RN-05; CA-07).
        for (var indice = 0; indice < ordem.Count - 1; indice++)
        {
            var atual = coordenadasDaRota[ordem[indice]];
            var distancias = ordem
                .Skip(indice + 1)
                .Select(id => DistanciaEmMetros(atual, coordenadasDaRota[id]))
                .ToList();

            Assert.AreEqual(
                distancias.Min(),
                distancias[0],
                0.001,
                "Cada item deve ser o vizinho mais próximo ainda não visitado.");
        }
    }

    [TestMethod]
    public async Task Retirada_de_outra_rota_ativa_e_recusada_sem_alterar_a_original()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var data = HojeLocal().AddDays(6);

        var retirada = await SemearRetiradaAsync(
            _organizacaoAId,
            _cidadaoAId,
            data,
            PeriodoDeRetirada.Manha);
        Guid rotaExistenteId;

        await using (var contexto = CriarContexto())
        {
            var rota = Rota.Criar(
                _organizacaoAId,
                data.AddDays(1),
                PeriodoDeRetirada.Tarde,
                Agora);
            rota.AdicionarItem(retirada, OrigemDaOrdem.Sugerida, Agora);
            rotaExistenteId = rota.Id;
            contexto.Rotas.Add(rota);
            await contexto.SaveChangesAsync();
        }

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/rotas",
            tokenAdmin,
            new
            {
                data = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                periodo = "Manha",
            });

        Assert.AreEqual(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.AreEqual(CodigosDeErro.RetiradaJaEmRota, await LerCodigoAsync(resposta));

        await using (var contexto = CriarContexto())
        {
            var original = await contexto.Rotas
                .Include(rota => rota.Itens)
                .AsNoTracking()
                .SingleAsync(rota => rota.Id == rotaExistenteId);
            Assert.AreEqual(1, original.Itens.Count);
            Assert.IsTrue(original.Itens[0].Ativa);
            Assert.AreEqual(
                0,
                await contexto.Rotas.CountAsync(rota => rota.DataLocal == data));
        }
    }

    [TestMethod]
    public async Task Reordenacao_manual_preserva_ordem_e_recusa_versao_desatualizada()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var data = HojeLocal().AddDays(8);

        _ = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);
        _ = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);

        var montada = await MontarAsync(cliente, tokenAdmin, data, "Manha");
        var versao = montada.GetProperty("versao").GetString();
        var itens = montada.GetProperty("itens").EnumerateArray()
            .Select(item => item.GetProperty("solicitacaoDeRetiradaId").GetGuid())
            .Reverse()
            .ToArray();

        var reordenada = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{montada.GetProperty("id").GetGuid()}/ordem",
            tokenAdmin,
            new
            {
                versao,
                itens = itens.Select((id, indice) => new
                {
                    solicitacaoDeRetiradaId = id,
                    ordem = indice + 1,
                }),
            });

        AssertStatus(HttpStatusCode.OK, reordenada);

        using (var corpo = JsonDocument.Parse(await reordenada.Content.ReadAsStringAsync()))
        {
            var novosItens = corpo.RootElement.GetProperty("itens").EnumerateArray().ToList();
            CollectionAssert.AreEqual(
                itens,
                novosItens
                    .Select(item => item.GetProperty("solicitacaoDeRetiradaId").GetGuid())
                    .ToArray(),
                "A ordem informada deve ser preservada.");
            Assert.IsTrue(
                novosItens.All(item => item.GetProperty("origemDaOrdem").GetString() == "Manual"));
        }

        var repetida = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{montada.GetProperty("id").GetGuid()}/ordem",
            tokenAdmin,
            new
            {
                versao,
                itens = itens.Select((id, indice) => new
                {
                    solicitacaoDeRetiradaId = id,
                    ordem = indice + 1,
                }),
            });

        Assert.AreEqual(HttpStatusCode.Conflict, repetida.StatusCode);
        Assert.AreEqual(CodigosDeErro.VersaoDesatualizada, await LerCodigoAsync(repetida));
    }

    [TestMethod]
    public async Task Atribuicao_aceita_apenas_coletor_ativo_da_organizacao()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var data = HojeLocal().AddDays(10);

        _ = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Manha);

        var montada = await MontarAsync(cliente, tokenAdmin, data, "Manha");
        var versao = montada.GetProperty("versao").GetString();
        var rotaId = montada.GetProperty("id").GetGuid();

        var invalido = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{rotaId}/coletor",
            tokenAdmin,
            new { coletorUsuarioId = _adminAId, versao });

        Assert.AreEqual(HttpStatusCode.BadRequest, invalido.StatusCode);

        var atribuida = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{rotaId}/coletor",
            tokenAdmin,
            new { coletorUsuarioId = _coletorAId, versao });

        AssertStatus(HttpStatusCode.OK, atribuida);
        using var corpo = JsonDocument.Parse(await atribuida.Content.ReadAsStringAsync());
        Assert.AreEqual(
            _coletorAId,
            corpo.RootElement.GetProperty("coletorUsuarioId").GetGuid());
    }

    [TestMethod]
    public async Task Transicoes_de_estado_respeitam_o_fluxo_e_recusam_invalidas()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var data = HojeLocal().AddDays(12);

        _ = await SemearRetiradaAsync(_organizacaoAId, _cidadaoAId, data, PeriodoDeRetirada.Tarde);

        var montada = await MontarAsync(cliente, tokenAdmin, data, "Tarde");
        var rotaId = montada.GetProperty("id").GetGuid();

        var iniciada = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/rotas/{rotaId}/iniciar",
            tokenAdmin,
            new { versao = montada.GetProperty("versao").GetString() });
        AssertStatus(HttpStatusCode.OK, iniciada);

        string versaoEmAndamento;
        using (var corpo = JsonDocument.Parse(await iniciada.Content.ReadAsStringAsync()))
        {
            Assert.AreEqual("EmAndamento", corpo.RootElement.GetProperty("estado").GetString());
            versaoEmAndamento = corpo.RootElement.GetProperty("versao").GetString()!;
        }

        var iniciarNovamente = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/rotas/{rotaId}/iniciar",
            tokenAdmin,
            new { versao = versaoEmAndamento });
        Assert.AreEqual(HttpStatusCode.Conflict, iniciarNovamente.StatusCode);
        Assert.AreEqual(CodigosDeErro.EstadoInvalido, await LerCodigoAsync(iniciarNovamente));

        var concluida = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/rotas/{rotaId}/concluir",
            tokenAdmin,
            new { versao = versaoEmAndamento });
        AssertStatus(HttpStatusCode.OK, concluida);

        string versaoConcluida;
        using (var corpo = JsonDocument.Parse(await concluida.Content.ReadAsStringAsync()))
        {
            Assert.AreEqual("Concluida", corpo.RootElement.GetProperty("estado").GetString());
            versaoConcluida = corpo.RootElement.GetProperty("versao").GetString()!;
        }

        var cancelarConcluida = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/rotas/{rotaId}/cancelar",
            tokenAdmin,
            new { versao = versaoConcluida });
        Assert.AreEqual(HttpStatusCode.Conflict, cancelarConcluida.StatusCode);
        Assert.AreEqual(CodigosDeErro.EstadoInvalido, await LerCodigoAsync(cancelarConcluida));
    }

    [TestMethod]
    public async Task Cidadao_nao_acessa_rotas()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenCidadao = await EntrarAsync(cliente, _emailCidadaoA);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            "/api/v1/rotas",
            tokenCidadao);

        Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    private static async Task<JsonElement> MontarAsync(
        HttpClient cliente,
        string token,
        DateOnly data,
        string periodo)
    {
        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/rotas",
            token,
            new
            {
                data = data.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                periodo,
            });

        AssertStatus(HttpStatusCode.Created, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return corpo.RootElement.Clone();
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

        await using (var escopo = _fabrica.Services.CreateAsyncScope())
        {
            var registrarOrganizacao = escopo.ServiceProvider
                .GetRequiredService<RegistrarOrganizacaoHandler>();
            var registrarCidadao = escopo.ServiceProvider
                .GetRequiredService<RegistrarCidadaoHandler>();
            var coletores = escopo.ServiceProvider
                .GetRequiredService<IGerenciamentoDeColetores>();

            var sufixo = Guid.NewGuid().ToString("N");
            _emailAdminA = $"admin.a.{sufixo}@example.org";
            _emailAdminB = $"admin.b.{sufixo}@example.org";
            _emailCidadaoA = $"cidadao.a.{sufixo}@example.org";
            var emailCidadaoB = $"cidadao.b.{sufixo}@example.org";

            var organizacaoA = await registrarOrganizacao.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Cooperativa Alfa {sufixo}",
                    Tipo: TipoOrganizacao.Cooperativa,
                    Usuario: _emailAdminA,
                    Email: _emailAdminA,
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(organizacaoA.Errors, "registro da organização A");
            _organizacaoAId = organizacaoA.Value.OrganizacaoId;
            _adminAId = organizacaoA.Value.AdministradorId;

            var organizacaoB = await registrarOrganizacao.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Associação Beta {sufixo}",
                    Tipo: TipoOrganizacao.Associacao,
                    Usuario: _emailAdminB,
                    Email: _emailAdminB,
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(organizacaoB.Errors, "registro da organização B");
            _organizacaoBId = organizacaoB.Value.OrganizacaoId;
            _adminBId = organizacaoB.Value.AdministradorId;

            var cidadaoA = await registrarCidadao.ExecutarAsync(
                new RegistroDeCidadaoEntrada(
                    Nome: "Ana Souza",
                    Email: _emailCidadaoA,
                    Telefone: "(62) 99999-0000",
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(cidadaoA.Errors, "registro do cidadão A");
            _cidadaoAId = cidadaoA.Value.UsuarioId;

            var cidadaoB = await registrarCidadao.ExecutarAsync(
                new RegistroDeCidadaoEntrada(
                    Nome: "Bruno Lima",
                    Email: emailCidadaoB,
                    Telefone: "(62) 98888-0000",
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(cidadaoB.Errors, "registro do cidadão B");
            _cidadaoBId = cidadaoB.Value.UsuarioId;

            var coletor = await coletores.CriarAsync(
                _organizacaoAId,
                new CriarColetorEntrada(
                    Nome: "Coletor Um",
                    Usuario: $"coletor.um.{sufixo}",
                    Email: $"coletor.um.{sufixo}@example.org",
                    Senha: Senha),
                CancellationToken.None);
            AssertarSucesso(coletor.Errors, "criação do coletor A");
            _coletorAId = coletor.Value.Id;
        }

        await using (var contexto = CriarContexto())
        {
            _tipoResiduoId = await contexto.TiposResiduo
                .AsNoTracking()
                .OrderBy(tipo => tipo.Codigo)
                .Select(tipo => tipo.Id)
                .FirstAsync();
        }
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

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_conexao, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;

        return new ColetaSeletivaDbContext(options, new TenantContext());
    }

    private static async Task<Guid> SemearRetiradaAsync(
        Guid organizacaoId,
        Guid cidadaoId,
        DateOnly data,
        PeriodoDeRetirada periodo,
        bool agendar = true)
    {
        var solicitacao = SolicitacaoDeRetirada.Criar(
            organizacaoId,
            cidadaoId,
            "Ana Souza",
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
            data,
            periodo,
            [(_tipoResiduoId, 1m)],
            organizacaoId == _organizacaoAId ? _adminAId : _adminBId,
            Agora);

        if (agendar)
        {
            solicitacao.Agendar(
                organizacaoId == _organizacaoAId ? _adminAId : _adminBId,
                Agora);
        }

        await using var contexto = CriarContexto();
        contexto.SolicitacoesDeRetirada.Add(solicitacao);
        await contexto.SaveChangesAsync();

        return solicitacao.Id;
    }

    private static DateOnly HojeLocal() =>
        DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-3));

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
        var token = corpo.RootElement.GetProperty("tokenDeAcesso").GetString();

        Assert.IsFalse(string.IsNullOrWhiteSpace(token), "O login deve devolver um token.");

        return token!;
    }

    private static async Task<string?> LerCodigoAsync(HttpResponseMessage resposta)
    {
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

        return corpo.RootElement.TryGetProperty("code", out var codigo)
            ? codigo.GetString()
            : null;
    }

    private static double DistanciaEmMetros(
        (double Latitude, double Longitude) origem,
        (double Latitude, double Longitude) destino)
    {
        const double RaioDaTerraEmMetros = 6_371_000d;

        static double Radianos(double graus) => graus * Math.PI / 180d;

        var dLat = Radianos(destino.Latitude - origem.Latitude);
        var dLon = Radianos(destino.Longitude - origem.Longitude);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
            + Math.Cos(Radianos(origem.Latitude))
            * Math.Cos(Radianos(destino.Latitude))
            * Math.Pow(Math.Sin(dLon / 2), 2);

        return 2 * RaioDaTerraEmMetros * Math.Asin(Math.Min(1, Math.Sqrt(a)));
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
}

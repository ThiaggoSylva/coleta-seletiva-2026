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
/// Sincronização em lote das execuções offline, com resultado por item,
/// idempotência por chave e conflito preservado (RF-16; RN-07; RN-08; DT-29).
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class SincronizacaoApiTests
{
    private const string NomeBanco = "ColetaSeletivaSincronizacaoApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;

    private static readonly DateTimeOffset Agora =
        new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    private static ApiDeTeste _fabrica = null!;
    private static string _conexao = null!;
    private static Guid _organizacaoId;
    private static Guid _adminId;
    private static Guid _cidadaoId;
    private static Guid _tipoResiduoId;
    private static string _emailAdmin = null!;
    private static string _emailColetor = null!;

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
    public async Task Lote_misto_devolve_resultado_por_item_sem_aplicar_conflito()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdmin);
        var tokenColetor = await EntrarAsync(cliente, _emailColetor);
        var data = HojeLocal().AddDays(4);

        var valida = await SemearRetiradaAsync(data);
        var cancelada = await SemearRetiradaAsync(data);
        var rota = await MontarEAtribuirAsync(cliente, tokenAdmin, data);

        await using (var contexto = CriarContexto())
        {
            var solicitacao = await contexto.SolicitacoesDeRetirada
                .SingleAsync(item => item.Id == cancelada);
            solicitacao.Cancelar(_adminId, Agora.AddHours(1));
            await contexto.SaveChangesAsync();
        }

        var chaveValida = Guid.NewGuid();
        var chaveCancelada = Guid.NewGuid();

        var resposta = await EnviarSincronizacaoAsync(
            cliente,
            tokenColetor,
            rota,
            [(chaveValida, valida), (chaveCancelada, cancelada)]);

        AssertStatus((HttpStatusCode)207, resposta);
        var resultados = await LerResultadosAsync(resposta);

        Assert.AreEqual("aplicado", resultados.Single(item => item.Chave == chaveValida).Situacao);
        Assert.AreEqual(
            "conflito",
            resultados.Single(item => item.Chave == chaveCancelada).Situacao);
        Assert.AreEqual(
            "A retirada foi cancelada.",
            resultados.Single(item => item.Chave == chaveCancelada).Motivo);

        await using var verificacao = CriarContexto();
        Assert.AreEqual(
            1,
            await verificacao.RegistrosDeVolume.CountAsync(volume => volume.SolicitacaoId == valida),
            "O item em conflito não pode gerar volume.");
        Assert.AreEqual(
            0,
            await verificacao.RegistrosDeVolume.CountAsync(
                volume => volume.SolicitacaoId == cancelada),
            "A retirada cancelada não pode gerar volume.");
    }

    [TestMethod]
    public async Task Reenvio_do_lote_nao_duplica_volume_nem_chave()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdmin);
        var tokenColetor = await EntrarAsync(cliente, _emailColetor);
        var data = HojeLocal().AddDays(6);

        var retirada = await SemearRetiradaAsync(data);
        var rota = await MontarEAtribuirAsync(cliente, tokenAdmin, data);
        var chave = Guid.NewGuid();

        var primeira = await EnviarSincronizacaoAsync(
            cliente,
            tokenColetor,
            rota,
            [(chave, retirada)]);
        AssertStatus(HttpStatusCode.OK, primeira);
        Assert.AreEqual("aplicado", (await LerResultadosAsync(primeira)).Single().Situacao);

        var segunda = await EnviarSincronizacaoAsync(
            cliente,
            tokenColetor,
            rota,
            [(chave, retirada)]);
        AssertStatus(HttpStatusCode.OK, segunda);
        Assert.AreEqual("aplicado", (await LerResultadosAsync(segunda)).Single().Situacao);

        await using var verificacao = CriarContexto();
        Assert.AreEqual(
            1,
            await verificacao.RegistrosDeVolume.CountAsync(volume => volume.SolicitacaoId == retirada),
            "Reenviar a mesma chave não pode criar segundo volume.");
        Assert.AreEqual(
            1,
            await verificacao.ChavesDeSincronizacao.CountAsync(item => item.Chave == chave),
            "A chave aplicada deve ser persistida uma única vez.");
    }

    [TestMethod]
    public async Task Retirada_fora_da_rota_ativa_volta_como_conflito()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdmin);
        var tokenColetor = await EntrarAsync(cliente, _emailColetor);
        var data = HojeLocal().AddDays(8);

        _ = await SemearRetiradaAsync(data);
        var rota = await MontarEAtribuirAsync(cliente, tokenAdmin, data);
        var foraDaRota = await SemearRetiradaAsync(data.AddDays(1));

        var resposta = await EnviarSincronizacaoAsync(
            cliente,
            tokenColetor,
            rota,
            [(Guid.NewGuid(), foraDaRota)]);

        AssertStatus((HttpStatusCode)207, resposta);
        var resultado = (await LerResultadosAsync(resposta)).Single();
        Assert.AreEqual("conflito", resultado.Situacao);
        Assert.AreEqual("A retirada não pertence à sua rota ativa.", resultado.Motivo);

        await using var verificacao = CriarContexto();
        Assert.AreEqual(
            0,
            await verificacao.RegistrosDeVolume.CountAsync(
                volume => volume.SolicitacaoId == foraDaRota));
    }

    [TestMethod]
    public async Task Equipe_da_organizacao_nao_acessa_sincronizacao_do_coletor()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdmin);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/coletor/sincronizacoes",
            tokenAdmin,
            new { execucoes = Array.Empty<object>() });

        Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    private static async Task<JsonElement> MontarEAtribuirAsync(
        HttpClient cliente,
        string tokenAdmin,
        DateOnly data)
    {
        var montada = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/rotas",
            tokenAdmin,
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

        var atribuida = await EnviarAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/rotas/{rotaId}/coletor",
            tokenAdmin,
            new { coletorUsuarioId = await ObterColetorIdAsync(), versao });
        AssertStatus(HttpStatusCode.OK, atribuida);

        return rota;
    }

    private static async Task<HttpResponseMessage> EnviarSincronizacaoAsync(
        HttpClient cliente,
        string token,
        JsonElement rota,
        IReadOnlyList<(Guid Chave, Guid Solicitacao)> execucoes)
    {
        var rotaId = rota.GetProperty("id").GetGuid();
        var versao = rota.GetProperty("versao").GetString();

        return await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/coletor/sincronizacoes",
            token,
            new
            {
                execucoes = execucoes.Select(execucao => new
                {
                    chaveSincronizacao = execucao.Chave,
                    rotaId,
                    versaoDaRota = versao,
                    solicitacaoDeRetiradaId = execucao.Solicitacao,
                    quantidades = new[] { new { tipoResiduoId = _tipoResiduoId, quantidade = 2m } },
                    instanteLocal = Agora.ToString("O", CultureInfo.InvariantCulture),
                }),
            });
    }

    private static async Task<List<ResultadoDaSincronizacao>> LerResultadosAsync(
        HttpResponseMessage resposta)
    {
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

        return corpo.RootElement
            .GetProperty("resultados")
            .EnumerateArray()
            .Select(item => new ResultadoDaSincronizacao(
                item.GetProperty("chaveSincronizacao").GetGuid(),
                item.GetProperty("situacao").GetString()!,
                item.TryGetProperty("motivo", out var motivo) ? motivo.GetString() : null))
            .ToList();
    }

    private sealed record ResultadoDaSincronizacao(Guid Chave, string Situacao, string? Motivo);

    private static async Task<Guid> ObterColetorIdAsync()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdmin);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Get,
            "/api/v1/coletores",
            token);
        AssertStatus(HttpStatusCode.OK, resposta);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return corpo.RootElement.EnumerateArray().Single().GetProperty("id").GetGuid();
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
            _emailAdmin = $"admin.sync.{sufixo}@example.org";
            var emailCidadao = $"cidadao.sync.{sufixo}@example.org";
            _emailColetor = $"coletor.sync.{sufixo}@example.org";

            var organizacao = await registrarOrganizacao.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Cooperativa Sync {sufixo}",
                    Tipo: TipoOrganizacao.Cooperativa,
                    Usuario: _emailAdmin,
                    Email: _emailAdmin,
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(organizacao.Errors, "registro da organização");
            _organizacaoId = organizacao.Value.OrganizacaoId;
            _adminId = organizacao.Value.AdministradorId;

            var cidadao = await registrarCidadao.ExecutarAsync(
                new RegistroDeCidadaoEntrada(
                    Nome: "Ana Souza",
                    Email: emailCidadao,
                    Telefone: "(62) 99999-0000",
                    Senha: Senha),
                Guid.NewGuid());
            AssertarSucesso(cidadao.Errors, "registro do cidadão");
            _cidadaoId = cidadao.Value.UsuarioId;

            var coletor = await coletores.CriarAsync(
                _organizacaoId,
                new CriarColetorEntrada(
                    Nome: "Coletor Sync",
                    Usuario: $"coletor.sync.{sufixo}",
                    Email: _emailColetor,
                    Senha: Senha),
                CancellationToken.None);
            AssertarSucesso(coletor.Errors, "criação do coletor");
        }

        await using (var contexto = CriarContexto())
        {
            // A conta do coletor nasce com troca de senha pendente; o teste
            // libera o acesso para exercitar a sincronização.
            await contexto.Usuarios
                .Where(usuario => usuario.Email == _emailColetor)
                .ExecuteUpdateAsync(atualizacao =>
                    atualizacao.SetProperty(usuario => usuario.TrocaSenhaPendente, false));

            _tipoResiduoId = await contexto.TiposResiduo
                .AsNoTracking()
                .OrderBy(tipo => tipo.Codigo)
                .Select(tipo => tipo.Id)
                .FirstAsync();

            var vinculoExistente = await contexto.OrganizacaoTipos.AnyAsync(
                vinculo => vinculo.OrganizacaoId == _organizacaoId
                    && vinculo.TipoResiduoId == _tipoResiduoId);

            if (vinculoExistente)
            {
                await contexto.OrganizacaoTipos
                    .Where(vinculo => vinculo.OrganizacaoId == _organizacaoId)
                    .ExecuteUpdateAsync(atualizacao =>
                        atualizacao.SetProperty(
                            vinculo => vinculo.AceitaRetiradaDomiciliar,
                            true));
            }
            else
            {
                var vinculo = OrganizacaoTipo.Criar(
                    _tipoResiduoId,
                    aceitaRetiradaDomiciliar: true,
                    DateTimeOffset.UtcNow);
                ((IEntidadeDaOrganizacao)vinculo).OrganizacaoId = _organizacaoId;
                contexto.OrganizacaoTipos.Add(vinculo);
                await contexto.SaveChangesAsync();
            }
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

    private static async Task<Guid> SemearRetiradaAsync(DateOnly data)
    {
        var solicitacao = SolicitacaoDeRetirada.Criar(
            _organizacaoId,
            _cidadaoId,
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
            PeriodoDeRetirada.Manha,
            [(_tipoResiduoId, 1m)],
            _adminId,
            Agora);

        solicitacao.Agendar(_adminId, Agora);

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

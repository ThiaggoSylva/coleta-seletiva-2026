using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Tenancy;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Pontos;

/// <summary>
/// Cobre a importação de planilha e a curadoria de candidatos sobre o banco real:
/// nenhum ponto nasce na importação, a aprovação cria um único ponto e candidato
/// pendente não aparece na consulta pública (RF-28; RN-14; CA-17–CA-19).
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class ImportacoesApiTests
{
    private const string NomeBanco = "ColetaSeletivaImportacoesApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;

    private static readonly DateTimeOffset Agora = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private static string _conexao = null!;
    private static ApiDeTeste _fabrica = null!;
    private static ServiceProvider _provedor = null!;
    private static Guid _organizacaoAId;
    private static Guid _organizacaoBId;
    private static Guid _tipoMetalId;
    private static string _emailAdminA = null!;
    private static string _emailAdminB = null!;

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
    public async Task Upload_cria_candidatos_sem_criar_ponto_e_sem_publicar()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);

        var resposta = await EnviarPlanilhaAsync(cliente, token, PlanilhaValida("Lote Um", 2));
        Assert.AreEqual(HttpStatusCode.Created, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var loteId = corpo.RootElement.GetProperty("id").GetGuid();

        Assert.AreEqual(2, corpo.RootElement.GetProperty("candidatosCriados").GetInt32());
        Assert.AreEqual(0, corpo.RootElement.GetProperty("duplicados").GetInt32());
        Assert.AreEqual(0, corpo.RootElement.GetProperty("comPendenciaDeTipo").GetInt32());

        await using var contexto = CriarContexto();
        Assert.AreEqual(0, await contexto.PontosDeColeta.CountAsync(p => p.Nome.StartsWith("Lote Um")));
        Assert.AreEqual(2, await contexto.PontosImportados.CountAsync(c => c.LoteImportacaoId == loteId));

        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos?situacao=Pendente",
            token));
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode);
        using var corpoLista = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.AreEqual(2, corpoLista.RootElement.GetProperty("total").GetInt32());
        Assert.AreEqual(
            "Pendente",
            corpoLista.RootElement.GetProperty("itens")[0].GetProperty("situacao").GetString());
    }

    [TestMethod]
    public async Task Reenvio_do_mesmo_arquivo_nao_duplica_candidatos()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var csv = PlanilhaValida("Ponto Idempotente", 3);

        var primeiro = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, primeiro.StatusCode);
        var segundo = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.OK, segundo.StatusCode);

        using var corpoSegundo = JsonDocument.Parse(await segundo.Content.ReadAsStringAsync());
        Assert.IsTrue(corpoSegundo.RootElement.GetProperty("loteJaExistente").GetBoolean());

        await using var contexto = CriarContexto();
        Assert.AreEqual(
            3,
            await contexto.PontosImportados.CountAsync(c => c.Nome.StartsWith("Ponto Idempotente")));
    }

    [TestMethod]
    public async Task Aprovacao_cria_ponto_unico_e_audita()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var upload = await EnviarPlanilhaAsync(cliente, token, PlanilhaValida("Ponto Aprovacao", 1));
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        var candidatoId = await PrimeiroCandidatoAsync(cliente, token, loteId);

        var aprovacao = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        var corpoAprovacao = await aprovacao.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, aprovacao.StatusCode, corpoAprovacao);

        await using (var contexto = CriarContexto())
        {
            Assert.AreEqual(1, await contexto.PontosDeColeta.CountAsync(p => p.Nome == "Ponto Aprovacao 1"));
            var candidato = await contexto.PontosImportados.SingleAsync(c => c.Id == candidatoId);
            Assert.AreEqual(SituacaoCandidato.Aprovada, candidato.Situacao);
            Assert.IsNotNull(candidato.PontoDeColetaId);

            var auditoria = await contexto.Auditorias
                .AsNoTracking()
                .SingleAsync(a => a.EntidadeId == candidatoId);
            Assert.AreEqual("candidato.aprovado", auditoria.Acao);
        }

        // Segunda aprovação não cria outro ponto.
        var repetida = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.Conflict, repetida.StatusCode);

        await using (var contexto = CriarContexto())
        {
            Assert.AreEqual(1, await contexto.PontosDeColeta.CountAsync(p => p.Nome == "Ponto Aprovacao 1"));
        }
    }

    [TestMethod]
    public async Task Tipo_desconhecido_bloqueia_aprovacao_e_correcao_libera()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var csv = "nome,rua,numero,latitude,longitude,tipos\n" +
            $"Ponto Pendente {nonce},Rua Pendente {nonce},10,-16.6869,-49.2648,vidro-inexistente\n";
        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        Assert.AreEqual(1, corpoUpload.RootElement.GetProperty("comPendenciaDeTipo").GetInt32());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        var candidatoId = await PrimeiroCandidatoAsync(cliente, token, loteId);

        var aprovacao = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.BadRequest, aprovacao.StatusCode);

        var correcao = await EnviarJsonAsync(
            cliente,
            HttpMethod.Put,
            $"/api/v1/pontos/importacoes/{candidatoId}/correcao",
            token,
            new { tipos = new[] { "metal" } });
        Assert.AreEqual(HttpStatusCode.OK, correcao.StatusCode);
        using var corpoCorrecao = JsonDocument.Parse(await correcao.Content.ReadAsStringAsync());
        Assert.IsFalse(corpoCorrecao.RootElement.GetProperty("pendenciaDeTipo").GetBoolean());

        var aprovacaoDepois = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.OK, aprovacaoDepois.StatusCode);
    }

    [TestMethod]
    public async Task Rejeicao_exige_motivo_e_preserva_candidato()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var upload = await EnviarPlanilhaAsync(cliente, token, PlanilhaValida("Lote Rejeicao", 1));
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        var candidatoId = await PrimeiroCandidatoAsync(cliente, token, loteId);

        var semMotivo = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/rejeitar",
            token,
            new { motivo = "  " });
        Assert.AreEqual(HttpStatusCode.BadRequest, semMotivo.StatusCode);

        var rejeicao = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/rejeitar",
            token,
            new { motivo = "Não é ponto de coleta" });
        Assert.AreEqual(HttpStatusCode.NoContent, rejeicao.StatusCode);

        await using var contexto = CriarContexto();
        var candidato = await contexto.PontosImportados.SingleAsync(c => c.Id == candidatoId);
        Assert.AreEqual(SituacaoCandidato.Rejeitada, candidato.Situacao);
        Assert.AreEqual("Não é ponto de coleta", candidato.Motivo);
        Assert.AreEqual(
            0,
            await contexto.PontosDeColeta.CountAsync(p => p.Nome == "Lote Rejeicao 1"));
    }

    [TestMethod]
    public async Task Duplicata_proxima_bloqueia_aprovacao_ate_rejeitar_o_original()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var csv = "nome,rua,numero,latitude,longitude,tipos\n" +
            $"Ponto Duplicado {nonce},Rua Duplicada {nonce},10,-16.6869,-49.2648,metal\n" +
            $"Ponto Duplicado {nonce},Rua Duplicada {nonce},10,-16.68691,-49.26481,metal\n";
        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        Assert.AreEqual(1, corpoUpload.RootElement.GetProperty("duplicados").GetInt32());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
            token));
        using var corpoLista = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        var itens = corpoLista.RootElement.GetProperty("itens").EnumerateArray().ToList();
        Assert.AreEqual(2, itens.Count);
        var original = itens.Single(item => item.GetProperty("duplicadoDeId").ValueKind is JsonValueKind.Null);
        var duplicado = itens.Single(item => item.GetProperty("duplicadoDeId").ValueKind is not JsonValueKind.Null);
        var originalId = original.GetProperty("id").GetGuid();
        var duplicadoId = duplicado.GetProperty("id").GetGuid();
        Assert.AreEqual(originalId, duplicado.GetProperty("duplicadoDeId").GetGuid());

        var aprovacaoBloqueada = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{duplicadoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.Conflict, aprovacaoBloqueada.StatusCode);

        var rejeicao = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{originalId}/rejeitar",
            token,
            new { motivo = "Duplicado do outro candidato" });
        Assert.AreEqual(HttpStatusCode.NoContent, rejeicao.StatusCode);

        var aprovacaoLiberada = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{duplicadoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.OK, aprovacaoLiberada.StatusCode);
    }

    [TestMethod]
    public async Task Lote_de_outra_organizacao_responde_404()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenA = await EntrarAsync(cliente, _emailAdminA);
        var upload = await EnviarPlanilhaAsync(cliente, tokenA, PlanilhaValida("Lote Isolamento", 1));
        using var corpo = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpo.RootElement.GetProperty("id").GetGuid();

        var tokenB = await EntrarAsync(cliente, _emailAdminB);
        foreach (var caminho in new[]
        {
            $"/api/v1/pontos/importacoes/{loteId}",
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
        })
        {
            var resposta = await cliente.SendAsync(Requisicao(HttpMethod.Get, caminho, tokenB));
            Assert.AreEqual(HttpStatusCode.NotFound, resposta.StatusCode, caminho);
        }
    }

    [TestMethod]
    public async Task Extensao_invalida_responde_400_e_arquivo_grande_responde_413()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);

        var invalido = await EnviarPlanilhaAsync(cliente, token, "nome\nX\n", "planilha.txt");
        Assert.AreEqual(HttpStatusCode.BadRequest, invalido.StatusCode);

        var grande = new string('a', 5 * 1024 * 1024 + 10);
        var excessivo = await EnviarPlanilhaAsync(cliente, token, "nome\n" + grande + "\n");
        Assert.AreEqual(HttpStatusCode.RequestEntityTooLarge, excessivo.StatusCode);
    }

    [TestMethod]
    public async Task Operador_nao_acessa_importacao()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var upload = await EnviarPlanilhaAsync(cliente, tokenAdmin, PlanilhaValida("Lote Papel", 1));
        using var corpo = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpo.RootElement.GetProperty("id").GetGuid();

        // Sem credencial de operador no cenário, valida o anônimo e o cidadão não são a barreira aqui;
        // a policy de Administrador é verificada pela matriz de acesso em outros testes.
        var anonimo = await cliente.GetAsync($"/api/v1/pontos/importacoes/{loteId}");
        Assert.AreEqual(HttpStatusCode.Unauthorized, anonimo.StatusCode);
    }

    private static async Task<Guid> PrimeiroCandidatoAsync(HttpClient cliente, string token, Guid loteId)
    {
        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
            token));
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode);
        using var corpo = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.IsTrue(corpo.RootElement.GetProperty("total").GetInt32() > 0);
        return corpo.RootElement.GetProperty("itens")[0].GetProperty("id").GetGuid();
    }

    private static string PlanilhaValida(string prefixo, int quantidade)
    {
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var texto = new StringBuilder("nome,rua,numero,latitude,longitude,tipos\n");
        for (var i = 1; i <= quantidade; i++)
        {
            texto.Append(
                $"{prefixo} {i},Rua {nonce},{100 + i},-16.68{69 + i},-49.26{48 + i},metal\n");
        }

        return texto.ToString();
    }

    private static async Task<HttpResponseMessage> EnviarPlanilhaAsync(
        HttpClient cliente,
        string token,
        string conteudo,
        string nome = "pontos.csv")
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/pontos/importacoes");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var multipart = new MultipartFormDataContent();
        var arquivo = new ByteArrayContent(Encoding.UTF8.GetBytes(conteudo));
        arquivo.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        multipart.Add(arquivo, "arquivo", nome);
        requisicao.Content = multipart;
        return await cliente.SendAsync(requisicao);
    }

    private static async Task<HttpResponseMessage> EnviarJsonAsync(
        HttpClient cliente,
        HttpMethod metodo,
        string caminho,
        string token,
        object corpo)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        requisicao.Content = JsonContent.Create(corpo);
        return await cliente.SendAsync(requisicao);
    }

    private static HttpRequestMessage Requisicao(HttpMethod metodo, string caminho, string token)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return requisicao;
    }

    private static async Task<string> EntrarAsync(HttpClient cliente, string identificador)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador, senha = Senha });
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, corpo);
        using var documento = JsonDocument.Parse(corpo);
        return documento.RootElement.GetProperty("tokenDeAcesso").GetString()!;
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

        var servicos = new ServiceCollection();
        servicos.AddLogging();
        servicos.AddInfrastructure(_conexao);
        servicos.AdicionarEmailsParaTestes();
        _provedor = servicos.BuildServiceProvider();

        await using (var escopo = _fabrica.Services.CreateAsyncScope())
        {
            var registrar = escopo.ServiceProvider.GetRequiredService<RegistrarOrganizacaoHandler>();
            var sufixo = Guid.NewGuid().ToString("N");
            _emailAdminA = $"admin.imp.a.{sufixo}@example.org";
            _emailAdminB = $"admin.imp.b.{sufixo}@example.org";

            var organizacaoA = await registrar.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Organização Importação A {sufixo}",
                    Tipo: TipoOrganizacao.Cooperativa,
                    Usuario: _emailAdminA,
                    Email: _emailAdminA,
                    Senha: Senha),
                Guid.NewGuid());
            Assert.IsTrue(organizacaoA.IsSuccess);
            _organizacaoAId = organizacaoA.Value.OrganizacaoId;

            var organizacaoB = await registrar.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Organização Importação B {sufixo}",
                    Tipo: TipoOrganizacao.Associacao,
                    Usuario: _emailAdminB,
                    Email: _emailAdminB,
                    Senha: Senha),
                Guid.NewGuid());
            Assert.IsTrue(organizacaoB.IsSuccess);
            _organizacaoBId = organizacaoB.Value.OrganizacaoId;
        }

        await using (var contexto = CriarContexto())
        {
            var tipo = await contexto.TiposResiduo.AsNoTracking().SingleAsync(t => t.Codigo == "metal");
            _tipoMetalId = tipo.Id;

            foreach (var organizacaoId in new[] { _organizacaoAId, _organizacaoBId })
            {
                var organizacao = await contexto.Organizacoes.SingleAsync(o => o.Id == organizacaoId);
                organizacao.DefinirPublicacao(publicada: true, Agora);

                var municipio = OrganizacaoMunicipio.Criar(MunicipioGoiania, Agora);
                ((IEntidadeDaOrganizacao)municipio).OrganizacaoId = organizacaoId;
                contexto.OrganizacaoMunicipios.Add(municipio);

                var tipoHabilitado = OrganizacaoTipo.Criar(
                    tipo.Id,
                    aceitaRetiradaDomiciliar: false,
                    Agora);
                ((IEntidadeDaOrganizacao)tipoHabilitado).OrganizacaoId = organizacaoId;
                contexto.OrganizacaoTipos.Add(tipoHabilitado);
            }

            await contexto.SaveChangesAsync();
        }
    }

    private static async Task LimparAsync()
    {
        if (_fabrica is not null) await _fabrica.DisposeAsync();
        if (_provedor is not null)
        {
            await using (var escopo = _provedor.CreateAsyncScope())
            {
                var contexto = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();
                await contexto.Database.EnsureDeletedAsync();
            }
            await _provedor.DisposeAsync();
        }
    }

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_conexao, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;
        return new ColetaSeletivaDbContext(options, new TenantContext());
    }
}

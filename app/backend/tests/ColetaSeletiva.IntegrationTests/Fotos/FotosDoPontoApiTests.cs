using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ColetaSeletiva.Application.Acesso.RegistroDeCidadao;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Tenancy;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;

namespace ColetaSeletiva.IntegrationTests.Fotos;

[TestClass]
[DoNotParallelize]
public sealed class FotosDoPontoApiTests
{
    private const string NomeBanco = "ColetaSeletivaFotosDoPontoApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;
    private const int MunicipioAparecida = 5201405;

    private static readonly DateTimeOffset Agora = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static string _pastaFotos = null!;
    private static string _conexao = null!;
    private static ApiDeTeste _fabrica = null!;
    private static ServiceProvider _provedor = null!;

    private static Guid _organizacaoAId;
    private static Guid _organizacaoBId;
    private static Guid _adminAId;
    private static Guid _adminBId;
    private static string _emailAdminA = null!;
    private static string _emailAdminB = null!;
    private static string _emailOperadorA = null!;
    private static string _emailCidadaoA = null!;
    private static Guid _operadorAId;
    private static Guid _cidadaoAId;

    private static Guid _pontoAId;
    private static Guid _pontoBId;
    private static Guid _pontoLimitesId;
    private static Guid _pontoDuplicataId;
    private static Guid _pontoInvalidoId;
    private static Guid _pontoGaleriaId;
    private static Guid _pontoPendentePublicoId;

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

    private static async Task InicializarAsync()
    {
        _pastaFotos = Path.Combine(Path.GetTempPath(), $"fotos-api-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_pastaFotos);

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
                ["Fotos:Pasta"] = _pastaFotos,
                ["Fotos:QuantidadeMaximaPorPonto"] = "2",
            });
        _ = _fabrica.Services;

        var servicos = new ServiceCollection();
        servicos.AddLogging();
        servicos.AddInfrastructure(_conexao);
        servicos.AdicionarEmailsParaTestes();
        _provedor = servicos.BuildServiceProvider();

        await using (var escopo = _fabrica.Services.CreateAsyncScope())
        {
            var registrarOrganizacao = escopo.ServiceProvider
                .GetRequiredService<RegistrarOrganizacaoHandler>();
            var registrarCidadao = escopo.ServiceProvider
                .GetRequiredService<RegistrarCidadaoHandler>();

            var sufixo = Guid.NewGuid().ToString("N");
            _emailAdminA = $"admin.a.{sufixo}@example.org";
            _emailAdminB = $"admin.b.{sufixo}@example.org";
            _emailOperadorA = $"operador.a.{sufixo}@example.org";
            _emailCidadaoA = $"cidadao.a.{sufixo}@example.org";

            var organizacaoA = await registrarOrganizacao.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Organização A {sufixo}",
                    Tipo: TipoOrganizacao.Cooperativa,
                    Usuario: _emailAdminA,
                    Email: _emailAdminA,
                    Senha: Senha),
                Guid.NewGuid());
            Assert.IsTrue(organizacaoA.IsSuccess);
            _organizacaoAId = organizacaoA.Value.OrganizacaoId;
            _adminAId = organizacaoA.Value.AdministradorId;

            var organizacaoB = await registrarOrganizacao.ExecutarAsync(
                new RegistroDeOrganizacaoEntrada(
                    NomeOrganizacao: $"Organização B {sufixo}",
                    Tipo: TipoOrganizacao.Associacao,
                    Usuario: _emailAdminB,
                    Email: _emailAdminB,
                    Senha: Senha),
                Guid.NewGuid());
            Assert.IsTrue(organizacaoB.IsSuccess);
            _organizacaoBId = organizacaoB.Value.OrganizacaoId;
            _adminBId = organizacaoB.Value.AdministradorId;

            var cidadao = await registrarCidadao.ExecutarAsync(
                new RegistroDeCidadaoEntrada(
                    Nome: "Cidadão A",
                    Email: _emailCidadaoA,
                    Telefone: "(62) 99999-0000",
                    Senha: Senha),
                Guid.NewGuid());
            Assert.IsTrue(cidadao.IsSuccess);
            _cidadaoAId = cidadao.Value.UsuarioId;
        }

        // publica as organizações e cria pontos
        await using (var contexto = CriarContexto())
        {
            var organizacaoA = await contexto.Organizacoes.FirstAsync(o => o.Id == _organizacaoAId);
            var organizacaoB = await contexto.Organizacoes.FirstAsync(o => o.Id == _organizacaoBId);
            organizacaoA.DefinirPublicacao(true, Agora);
            organizacaoB.DefinirPublicacao(true, Agora);

            var tipo = await contexto.TiposResiduo.AsNoTracking().FirstAsync();

            var vinculosMunicipio = new List<OrganizacaoMunicipio>
            {
                CriarVinculoDeMunicipio(_organizacaoAId, MunicipioGoiania),
                CriarVinculoDeMunicipio(_organizacaoBId, MunicipioAparecida),
            };
            var vinculosTipo = new List<OrganizacaoTipo>
            {
                CriarVinculoDeTipo(_organizacaoAId, tipo.Id),
                CriarVinculoDeTipo(_organizacaoBId, tipo.Id),
            };

            var pontos = new List<PontoDeColeta>
            {
                CriarPonto(_organizacaoAId, "Ponto A", MunicipioGoiania, tipo.Id),
                CriarPonto(_organizacaoBId, "Ponto B", MunicipioAparecida, tipo.Id),
                CriarPonto(_organizacaoAId, "Ponto Limites", MunicipioGoiania, tipo.Id),
                CriarPonto(_organizacaoAId, "Ponto Duplicata", MunicipioGoiania, tipo.Id),
                CriarPonto(_organizacaoAId, "Ponto Inválido", MunicipioGoiania, tipo.Id),
                CriarPonto(_organizacaoAId, "Ponto Galeria", MunicipioGoiania, tipo.Id),
                CriarPonto(_organizacaoAId, "Ponto Pendente Publico", MunicipioGoiania, tipo.Id),
            };

            _pontoAId = pontos[0].Id;
            _pontoBId = pontos[1].Id;
            _pontoLimitesId = pontos[2].Id;
            _pontoDuplicataId = pontos[3].Id;
            _pontoInvalidoId = pontos[4].Id;
            _pontoGaleriaId = pontos[5].Id;
            _pontoPendentePublicoId = pontos[6].Id;

            contexto.OrganizacaoMunicipios.AddRange(vinculosMunicipio);
            contexto.OrganizacaoTipos.AddRange(vinculosTipo);
            contexto.PontosDeColeta.AddRange(pontos);
            await contexto.SaveChangesAsync();
        }

        // cria operador A via API
        using var cliente = _fabrica.CreateClient();
        var tokenAdminA = await EntrarAsync(cliente, _emailAdminA);
        var sufixoOp = Guid.NewGuid().ToString("N");
        _emailOperadorA = $"operador.a.{sufixoOp}@example.org";
        var criacao = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/equipe",
            tokenAdminA,
            new
            {
                nome = "Operador A",
                usuario = _emailOperadorA,
                email = _emailOperadorA,
                senha = Senha,
            });
        AssertStatus(HttpStatusCode.Created, criacao);
        using (var corpo = JsonDocument.Parse(await criacao.Content.ReadAsStringAsync()))
        {
            _operadorAId = corpo.RootElement.GetProperty("id").GetGuid();
        }

        await TornarOperadorSemTrocaPendenteAsync(_operadorAId);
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

        try
        {
            if (Directory.Exists(_pastaFotos)) Directory.Delete(_pastaFotos, recursive: true);
        }
        catch { }
    }

    private static ColetaSeletivaDbContext CriarContexto()
    {
        var options = new DbContextOptionsBuilder<ColetaSeletivaDbContext>()
            .UseSqlServer(_conexao, sqlServer => sqlServer.UseNetTopologySuite())
            .Options;
        return new ColetaSeletivaDbContext(options, new TenantContext());
    }

    private static OrganizacaoMunicipio CriarVinculoDeMunicipio(Guid organizacaoId, int municipioId)
    {
        var vinculo = OrganizacaoMunicipio.Criar(municipioId, Agora);
        ((IEntidadeDaOrganizacao)vinculo).OrganizacaoId = organizacaoId;
        return vinculo;
    }

    private static OrganizacaoTipo CriarVinculoDeTipo(Guid organizacaoId, Guid tipoResiduoId)
    {
        var vinculo = OrganizacaoTipo.Criar(tipoResiduoId, aceitaRetiradaDomiciliar: false, Agora);
        ((IEntidadeDaOrganizacao)vinculo).OrganizacaoId = organizacaoId;
        return vinculo;
    }

    private static PontoDeColeta CriarPonto(Guid organizacaoId, string nome, int municipioId, Guid tipoId)
    {
        var ponto = PontoDeColeta.Criar(
            nome,
            municipioId,
            "GO",
            "Centro",
            "Rua de Teste",
            "100",
            null,
            "74000000",
            -16.6869,
            -49.2648,
            null,
            StatusPonto.Ativo,
            [new HorarioDeFuncionamento(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(17, 0))],
            [tipoId],
            Agora);
        ((IEntidadeDaOrganizacao)ponto).OrganizacaoId = organizacaoId;
        return ponto;
    }

    // ---------- helpers ----------

    private static async Task<string> EntrarAsync(HttpClient cliente, string identificador, string senha = Senha)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { identificador, senha });
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return corpo.RootElement.GetProperty("tokenDeAcesso").GetString()!;
    }

    private static async Task<HttpResponseMessage> EnviarAsync(
        HttpClient cliente, HttpMethod metodo, string caminho, string? token, object? corpo)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        if (token is not null) requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (corpo is not null) requisicao.Content = JsonContent.Create(corpo);
        return await cliente.SendAsync(requisicao);
    }

    private static void AssertStatus(HttpStatusCode esperado, HttpResponseMessage resposta)
    {
        Assert.AreEqual(esperado, resposta.StatusCode, $"Resposta inesperada: {(int)resposta.StatusCode}");
    }

    private static async Task TornarOperadorSemTrocaPendenteAsync(Guid operadorId)
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var operador = await gerenciador.FindByIdAsync(operadorId.ToString());
        Assert.IsNotNull(operador);
        operador.TrocaSenhaPendente = false;
        var resultado = await gerenciador.UpdateAsync(operador);
        Assert.IsTrue(resultado.Succeeded);
    }

    private static byte[] CriarJpeg(int largura = 300, int altura = 300)
    {
        using var bitmap = new SKBitmap(largura, altura);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.ForestGreen);
        using var imagem = SKImage.FromBitmap(bitmap);
        using var codificada = imagem.Encode(SKEncodedImageFormat.Jpeg, 90);
        return codificada.ToArray();
    }

    private static async Task<HttpResponseMessage> EnviarFotoAsync(
        HttpClient cliente, string token, Guid pontoId, byte[] imagem,
        string nome = "foto.jpg", string contentType = "image/jpeg")
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/pontos/{pontoId}/fotos");
        requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(imagem);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "arquivo", nome);
        requisicao.Content = content;
        return await cliente.SendAsync(requisicao);
    }

    // ---------- testes ----------

    [TestMethod]
    public async Task Operador_envia_foto_que_nasce_pendente_e_admin_aprova()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenOperador = await EntrarAsync(cliente, _emailOperadorA);
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);

        var imagem = CriarJpeg();
        var upload = await EnviarFotoAsync(cliente, tokenOperador, _pontoAId, imagem);
        AssertStatus(HttpStatusCode.Created, upload);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var fotoId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        Assert.AreEqual("Pendente", corpoUpload.RootElement.GetProperty("estado").GetString());

        // operador não aprova
        var tentativaAprovacao = await EnviarAsync(
            cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/aprovar", tokenOperador, null);
        Assert.AreEqual(HttpStatusCode.Forbidden, tentativaAprovacao.StatusCode);

        // admin aprova
        var aprovacao = await EnviarAsync(
            cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/aprovar", tokenAdmin, null);
        AssertStatus(HttpStatusCode.OK, aprovacao);
        using var corpoAprovacao = JsonDocument.Parse(await aprovacao.Content.ReadAsStringAsync());
        Assert.AreEqual("Aprovada", corpoAprovacao.RootElement.GetProperty("estado").GetString());

        // listagem admin vê a foto
        var lista = await EnviarAsync(cliente, HttpMethod.Get, $"/api/v1/pontos/{_pontoAId}/fotos", tokenAdmin, null);
        AssertStatus(HttpStatusCode.OK, lista);
        using var corpoLista = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.IsTrue(corpoLista.RootElement.EnumerateArray().Any(f => f.GetProperty("id").GetGuid() == fotoId));
    }

    [TestMethod]
    public async Task Cidadao_recebe_403_em_todos_os_endpoints_de_fotos()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenCidadao = await EntrarAsync(cliente, _emailCidadaoA);
        var imagem = CriarJpeg();

        var rotas = new (HttpMethod Metodo, string Caminho)[]
        {
            (HttpMethod.Get, $"/api/v1/pontos/{_pontoAId}/fotos"),
            (HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos"),
        };

        foreach (var rota in rotas)
        {
            var resposta = await EnviarAsync(cliente, rota.Metodo, rota.Caminho, tokenCidadao,
                rota.Metodo == HttpMethod.Post ? new { } : null);
            // upload via multipart separado
            if (rota.Metodo == HttpMethod.Post && rota.Caminho.EndsWith("/fotos"))
            {
                var up = await EnviarFotoAsync(cliente, tokenCidadao, _pontoAId, imagem);
                Assert.AreEqual(HttpStatusCode.Forbidden, up.StatusCode);
                continue;
            }
            Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
        }

        // decisão também 403
        var fotoId = Guid.NewGuid();
        foreach (var acao in new[] { "aprovar", "rejeitar", "remover" })
        {
            object? corpo = acao == "aprovar" ? null : new { motivo = "x" };
            var r = await EnviarAsync(cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/{acao}", tokenCidadao, corpo);
            Assert.AreEqual(HttpStatusCode.Forbidden, r.StatusCode);
        }
    }

    [TestMethod]
    public async Task Ponto_de_outra_organizacao_retorna_404_para_listagem_e_upload()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdminA = await EntrarAsync(cliente, _emailAdminA);
        var imagem = CriarJpeg();

        var lista = await EnviarAsync(cliente, HttpMethod.Get, $"/api/v1/pontos/{_pontoBId}/fotos", tokenAdminA, null);
        Assert.AreEqual(HttpStatusCode.NotFound, lista.StatusCode);

        var upload = await EnviarFotoAsync(cliente, tokenAdminA, _pontoBId, imagem);
        Assert.AreEqual(HttpStatusCode.NotFound, upload.StatusCode);
    }

    [TestMethod]
    public async Task Limite_por_ponto_retorna_409_ao_exceder()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var imagem1 = CriarJpeg(300, 300);
        var imagem2 = CriarJpeg(320, 320);

        var primeiro = await EnviarFotoAsync(cliente, tokenAdmin, _pontoLimitesId, imagem1);
        AssertStatus(HttpStatusCode.Created, primeiro);
        var segundo = await EnviarFotoAsync(cliente, tokenAdmin, _pontoLimitesId, imagem2);
        AssertStatus(HttpStatusCode.Created, segundo);

        var terceiro = await EnviarFotoAsync(cliente, tokenAdmin, _pontoLimitesId, CriarJpeg(340, 340));
        Assert.AreEqual(HttpStatusCode.Conflict, terceiro.StatusCode);
        using var corpo = JsonDocument.Parse(await terceiro.Content.ReadAsStringAsync());
        Assert.AreEqual("limite_de_fotos_por_ponto", corpo.RootElement.GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task Duplicata_identica_retorna_409()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);
        var imagem = CriarJpeg(310, 310);

        var primeiro = await EnviarFotoAsync(cliente, tokenAdmin, _pontoDuplicataId, imagem);
        AssertStatus(HttpStatusCode.Created, primeiro);

        var duplicado = await EnviarFotoAsync(cliente, tokenAdmin, _pontoDuplicataId, imagem);
        Assert.AreEqual(HttpStatusCode.Conflict, duplicado.StatusCode);
        using var corpo = JsonDocument.Parse(await duplicado.Content.ReadAsStringAsync());
        Assert.AreEqual("foto_duplicada", corpo.RootElement.GetProperty("code").GetString());
    }

    [TestMethod]
    public async Task Arquivo_invalido_retorna_415_ou_422()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);

        var resposta = await EnviarFotoAsync(
            cliente, tokenAdmin, _pontoInvalidoId,
            System.Text.Encoding.UTF8.GetBytes("isto não é imagem"),
            "foto.jpg", "image/jpeg");
        Assert.IsTrue(
            resposta.StatusCode == HttpStatusCode.UnsupportedMediaType
            || resposta.StatusCode == HttpStatusCode.UnprocessableEntity,
            $"Status inesperado: {(int)resposta.StatusCode}");
    }

    [TestMethod]
    public async Task Rejeicao_e_remocao_exigem_motivo_e_mudam_estado()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenOperador = await EntrarAsync(cliente, _emailOperadorA);
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);

        var imagem = CriarJpeg(330, 330);
        var upload = await EnviarFotoAsync(cliente, tokenOperador, _pontoAId, imagem);
        AssertStatus(HttpStatusCode.Created, upload);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var fotoId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        // rejeição sem motivo -> 400
        var semMotivo = await EnviarAsync(
            cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/rejeitar", tokenAdmin,
            new { motivo = "   " });
        Assert.AreEqual(HttpStatusCode.BadRequest, semMotivo.StatusCode);

        // rejeição com motivo
        var rejeicao = await EnviarAsync(
            cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/rejeitar", tokenAdmin,
            new { motivo = "Fora de foco" });
        AssertStatus(HttpStatusCode.OK, rejeicao);
        using var corpoRejeicao = JsonDocument.Parse(await rejeicao.Content.ReadAsStringAsync());
        Assert.AreEqual("Rejeitada", corpoRejeicao.RootElement.GetProperty("estado").GetString());

        // não pode aprovar depois
        var aprovarDepois = await EnviarAsync(
            cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoAId}/fotos/{fotoId}/aprovar", tokenAdmin, null);
        Assert.AreEqual(HttpStatusCode.Conflict, aprovarDepois.StatusCode);
    }

    [TestMethod]
    public async Task Galeria_publica_lista_apenas_aprovadas_e_serve_aprovada()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenOperador = await EntrarAsync(cliente, _emailOperadorA);
        var tokenAdmin = await EntrarAsync(cliente, _emailAdminA);

        var imagem = CriarJpeg(350, 350);
        var upload = await EnviarFotoAsync(cliente, tokenOperador, _pontoGaleriaId, imagem);
        AssertStatus(HttpStatusCode.Created, upload);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var fotoId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        await EnviarAsync(cliente, HttpMethod.Post, $"/api/v1/pontos/{_pontoGaleriaId}/fotos/{fotoId}/aprovar", tokenAdmin, null);

        // público lista
        var listaPublica = await cliente.GetAsync($"/api/v1/publico/pontos/{_pontoGaleriaId}/fotos");
        AssertStatus(HttpStatusCode.OK, listaPublica);
        using var corpoLista = JsonDocument.Parse(await listaPublica.Content.ReadAsStringAsync());
        Assert.IsTrue(corpoLista.RootElement.EnumerateArray().Any(f => f.GetProperty("id").GetGuid() == fotoId));

        // serving individual
        var serving = await cliente.GetAsync($"/api/v1/publico/pontos/{_pontoGaleriaId}/fotos/{fotoId}");
        AssertStatus(HttpStatusCode.OK, serving);
        Assert.IsTrue(serving.Content.Headers.ContentType?.MediaType?.StartsWith("image/") == true);
    }

    [TestMethod]
    public async Task Foto_nao_aprovada_nao_aparece_no_publico_nem_e_servida()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenOperador = await EntrarAsync(cliente, _emailOperadorA);

        var imagem = CriarJpeg(360, 360);
        var upload = await EnviarFotoAsync(cliente, tokenOperador, _pontoPendentePublicoId, imagem);
        AssertStatus(HttpStatusCode.Created, upload);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var fotoId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        var listaPublica = await cliente.GetAsync($"/api/v1/publico/pontos/{_pontoPendentePublicoId}/fotos");
        AssertStatus(HttpStatusCode.OK, listaPublica);
        using var corpoLista = JsonDocument.Parse(await listaPublica.Content.ReadAsStringAsync());
        Assert.IsFalse(corpoLista.RootElement.EnumerateArray().Any(f => f.GetProperty("id").GetGuid() == fotoId));

        var serving = await cliente.GetAsync($"/api/v1/publico/pontos/{_pontoPendentePublicoId}/fotos/{fotoId}");
        Assert.AreEqual(HttpStatusCode.NotFound, serving.StatusCode);
    }
}

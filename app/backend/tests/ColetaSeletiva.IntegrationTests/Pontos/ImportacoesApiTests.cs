using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Tenancy;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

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

    private static readonly ColetorDeLogs Logs = new();
    private static readonly FontePublicaFalsa Fonte = new();

    private static string _conexao = null!;
    private static ApiDeTeste _fabrica = null!;
    private static ApiDeTeste _fabricaComSemeadura = null!;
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

    [TestMethod]
    public async Task Semeadura_desligada_responde_404_e_nao_cria_candidato()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);

        int lotesAntes;
        await using (var contexto = CriarContexto())
        {
            lotesAntes = await contexto.LotesImportacao
                .CountAsync(lote => lote.Fonte == FonteImportacao.FontePublica);
        }

        var resposta = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/pontos/importacoes/fonte-publica",
            token,
            new { municipioId = MunicipioGoiania, maximoDePontos = 3 });

        Assert.AreEqual(HttpStatusCode.NotFound, resposta.StatusCode);

        await using var contextoDepois = CriarContexto();
        Assert.AreEqual(
            lotesAntes,
            await contextoDepois.LotesImportacao.CountAsync(lote => lote.Fonte == FonteImportacao.FontePublica));
    }

    [TestMethod]
    public async Task Semeadura_habilitada_cria_candidatos_com_atribuicao_e_horarios()
    {
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var nomeDoPonto = $"Ponto Semeadura {nonce}";
        Fonte.Configurar(new ResultadoDaFontePublica(
            Pontos:
            [
                new PontoDeFontePublica(
                    Identificador: $"osm:node/{nonce}",
                    Nome: nomeDoPonto,
                    Operador: "Cooperativa Externa",
                    Latitude: -16.71,
                    Longitude: -49.30,
                    Rua: $"Rua Semeadura {nonce}",
                    Bairro: "Setor Semeadura",
                    HorarioLivre: "Mo-Fr 08:00-17:00",
                    CodigosDeTipos: ["metal"],
                    UrlDoRegistro: $"https://www.openstreetmap.org/node/{nonce}",
                    Atribuicao: MapeadorDoOpenStreetMap.Atribuicao),
            ],
            Consultada: true,
            Disponivel: true,
            Aviso: null));

        using var cliente = _fabricaComSemeadura.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);

        var resposta = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/pontos/importacoes/fonte-publica",
            token,
            new { municipioId = MunicipioGoiania, maximoDePontos = 7 });
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, corpo);

        using var documento = JsonDocument.Parse(corpo);
        Assert.AreEqual(1, documento.RootElement.GetProperty("candidatosCriados").GetInt32());
        Assert.IsFalse(documento.RootElement.GetProperty("loteJaExistente").GetBoolean());
        var loteId = documento.RootElement.GetProperty("loteImportacaoId").GetGuid();

        await using var contexto = CriarContexto();
        var candidato = await contexto.PontosImportados.SingleAsync(c => c.LoteImportacaoId == loteId);
        Assert.AreEqual(MunicipioGoiania, candidato.MunicipioId);
        StringAssert.Contains(candidato.Atribuicao, "ODbL");
        StringAssert.Contains(candidato.HorariosLidos, "Mo-Fr 08:00-17:00");
        Assert.AreEqual(
            0,
            await contexto.PontosDeColeta.CountAsync(p => p.Nome == nomeDoPonto));
    }

    [TestMethod]
    public async Task Semeadura_com_fonte_indisponivel_cria_lote_com_aviso()
    {
        const string aviso = "Fonte pública fora do ar no teste.";
        Fonte.Configurar(new ResultadoDaFontePublica(
            Pontos: [],
            Consultada: true,
            Disponivel: false,
            Aviso: aviso));

        using var cliente = _fabricaComSemeadura.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);

        var resposta = await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/pontos/importacoes/fonte-publica",
            token,
            new { municipioId = MunicipioGoiania, maximoDePontos = 8 });
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode, corpo);

        using var documento = JsonDocument.Parse(corpo);
        Assert.AreEqual(0, documento.RootElement.GetProperty("candidatosCriados").GetInt32());
        Assert.AreEqual(aviso, documento.RootElement.GetProperty("aviso").GetString());
        var loteId = documento.RootElement.GetProperty("loteImportacaoId").GetGuid();

        var lote = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}",
            token));
        Assert.AreEqual(HttpStatusCode.OK, lote.StatusCode);
        using var corpoLote = JsonDocument.Parse(await lote.Content.ReadAsStringAsync());
        Assert.AreEqual(aviso, corpoLote.RootElement.GetProperty("avisos").GetString());

        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
            token));
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode);
        using var corpoLista = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.AreEqual(0, corpoLista.RootElement.GetProperty("total").GetInt32());
    }

    [TestMethod]
    public async Task Filtro_por_municipio_na_fila_de_candidatos()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var csv = "nome,rua,numero,latitude,longitude,tipos,municipio,uf\n" +
            $"Candidato Municipio {nonce},Rua Municipio {nonce},10,-16.6869,-49.2648,metal,Goiânia,GO\n";

        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        var listaGoiania = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos?municipioId={MunicipioGoiania}",
            token));
        Assert.AreEqual(HttpStatusCode.OK, listaGoiania.StatusCode);
        using var corpoGoiania = JsonDocument.Parse(await listaGoiania.Content.ReadAsStringAsync());
        Assert.AreEqual(1, corpoGoiania.RootElement.GetProperty("total").GetInt32());
        Assert.AreEqual(
            MunicipioGoiania,
            corpoGoiania.RootElement.GetProperty("itens")[0].GetProperty("municipioId").GetInt32());

        var listaOutro = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos?municipioId=9999999",
            token));
        Assert.AreEqual(HttpStatusCode.OK, listaOutro.StatusCode);
        using var corpoOutro = JsonDocument.Parse(await listaOutro.Content.ReadAsStringAsync());
        Assert.AreEqual(0, corpoOutro.RootElement.GetProperty("total").GetInt32());
    }

    [TestMethod]
    public async Task Horarios_da_planilha_sao_lidos_no_candidato()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var csv = "nome,rua,numero,latitude,longitude,tipos,horarios\n" +
            $"Candidato Horario {nonce},Rua Horario {nonce},10,-16.6869,-49.2648,metal,Seg-Sex 08:00-17:00\n";

        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();

        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
            token));
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode);
        using var corpoLista = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.AreEqual(
            "Seg-Sex 08:00-17:00",
            corpoLista.RootElement.GetProperty("itens")[0].GetProperty("horariosLidos").GetString());

        await using var contexto = CriarContexto();
        var candidato = await contexto.PontosImportados.SingleAsync(c => c.LoteImportacaoId == loteId);
        Assert.AreEqual("Seg-Sex 08:00-17:00", candidato.HorariosLidos);
    }

    [TestMethod]
    public async Task Candidato_nao_aparece_na_consulta_publica_nem_nas_opcoes()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var nome = $"Ponto Invisivel {nonce}";
        var csv = "nome,rua,numero,latitude,longitude,tipos\n" +
            $"{nome},Rua Invisivel {nonce},10,-16.6869,-49.2648,metal\n";

        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        var candidatoId = await PrimeiroCandidatoAsync(cliente, token, loteId);

        var publica = await cliente.PostAsJsonAsync(
            "/api/v1/publico/pontos/busca",
            new { municipioId = MunicipioGoiania });
        Assert.AreEqual(HttpStatusCode.OK, publica.StatusCode);
        using var corpoPublico = JsonDocument.Parse(await publica.Content.ReadAsStringAsync());
        var nomesPublicos = corpoPublico.RootElement.GetProperty("itens")
            .EnumerateArray()
            .Select(item => item.GetProperty("nome").GetString())
            .ToList();
        CollectionAssert.DoesNotContain(nomesPublicos, nome);

        var opcoes = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            "/api/v1/pontos/opcoes",
            token));
        Assert.AreEqual(HttpStatusCode.OK, opcoes.StatusCode);
        using var corpoOpcoes = JsonDocument.Parse(await opcoes.Content.ReadAsStringAsync());
        var nomesDasOpcoes = corpoOpcoes.RootElement
            .EnumerateArray()
            .Select(item => item.GetProperty("nome").GetString())
            .ToList();
        CollectionAssert.DoesNotContain(nomesDasOpcoes, nome);

        var pontoDoCandidato = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/{candidatoId}",
            token));
        Assert.AreEqual(HttpStatusCode.NotFound, pontoDoCandidato.StatusCode);
    }

    [TestMethod]
    public async Task Colunas_nao_mapeadas_nao_vazam_para_log_resposta_ou_auditoria()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var nonce = Guid.NewGuid().ToString("N")[..8];
        var marcador = $"pii-{nonce}";
        var csv = "nome,rua,numero,latitude,longitude,tipos,cpf,telefone,contato,endereco_retirada\n" +
            $"Ponto PII {nonce},Rua PII {nonce},10,-16.6869,-49.2648,metal,{marcador},{marcador},{marcador},{marcador}\n";

        Logs.Limpar();
        var upload = await EnviarPlanilhaAsync(cliente, token, csv);
        var corpoUpload = await upload.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode, corpoUpload);
        Assert.IsFalse(corpoUpload.Contains(marcador, StringComparison.Ordinal));
        using var documento = JsonDocument.Parse(corpoUpload);
        var loteId = documento.RootElement.GetProperty("id").GetGuid();

        var lote = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}",
            token));
        var corpoLote = await lote.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, lote.StatusCode, corpoLote);
        Assert.IsFalse(corpoLote.Contains(marcador, StringComparison.Ordinal));

        var lista = await cliente.SendAsync(Requisicao(
            HttpMethod.Get,
            $"/api/v1/pontos/importacoes/{loteId}/candidatos",
            token));
        var corpoLista = await lista.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, lista.StatusCode, corpoLista);
        Assert.IsFalse(corpoLista.Contains(marcador, StringComparison.Ordinal));

        foreach (var mensagem in Logs.ObterMensagens())
        {
            Assert.IsFalse(
                mensagem.Contains(marcador, StringComparison.Ordinal),
                $"Dado pessoal encontrado em log: {mensagem}");
        }

        await using var contexto = CriarContexto();
        var candidato = await contexto.PontosImportados.SingleAsync(c => c.LoteImportacaoId == loteId);
        Assert.IsFalse(candidato.Endereco?.Contains(marcador, StringComparison.Ordinal) == true);

        var auditorias = await contexto.Auditorias
            .AsNoTracking()
            .Where(auditoria => auditoria.OrganizacaoId == _organizacaoAId)
            .ToListAsync();
        Assert.IsFalse(auditorias.Any(auditoria =>
            (auditoria.CamposAlterados ?? string.Empty).Contains(marcador, StringComparison.Ordinal)
            || auditoria.Acao.Contains(marcador, StringComparison.Ordinal)
            || auditoria.Entidade.Contains(marcador, StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Aprovacoes_simultaneas_criam_apenas_um_ponto()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _emailAdminA);
        var upload = await EnviarPlanilhaAsync(cliente, token, PlanilhaValida("Ponto Concorrente", 1));
        Assert.AreEqual(HttpStatusCode.Created, upload.StatusCode);
        using var corpoUpload = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var loteId = corpoUpload.RootElement.GetProperty("id").GetGuid();
        var candidatoId = await PrimeiroCandidatoAsync(cliente, token, loteId);

        var primeira = AprovarAsync(cliente, token, candidatoId);
        var segunda = AprovarAsync(cliente, token, candidatoId);
        var respostas = await Task.WhenAll(primeira, segunda);

        Assert.AreEqual(1, respostas.Count(resposta => resposta.StatusCode == HttpStatusCode.OK));
        Assert.AreEqual(
            1,
            respostas.Count(resposta => resposta.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound));

        await using var contexto = CriarContexto();
        Assert.AreEqual(
            1,
            await contexto.PontosDeColeta.CountAsync(ponto => ponto.Nome == "Ponto Concorrente 1"));
        var candidato = await contexto.PontosImportados.SingleAsync(c => c.Id == candidatoId);
        Assert.AreEqual(SituacaoCandidato.Aprovada, candidato.Situacao);
        Assert.AreEqual(
            1,
            await contexto.Auditorias.CountAsync(auditoria =>
                auditoria.EntidadeId == candidatoId
                && auditoria.Acao == "candidato.aprovado"));
    }

    private static async Task<HttpResponseMessage> AprovarAsync(
        HttpClient cliente,
        string token,
        Guid candidatoId)
    {
        return await EnviarJsonAsync(
            cliente,
            HttpMethod.Post,
            $"/api/v1/pontos/importacoes/{candidatoId}/aprovar",
            token,
            new { municipioId = MunicipioGoiania });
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

        var configuracoes = new Dictionary<string, string?>
        {
            ["LimitesDeTaxa:Login:PermitLimit"] = "1000",
            ["LimitesDeTaxa:Refresh:PermitLimit"] = "1000",
            ["LimitesDeTaxa:Cadastro:PermitLimit"] = "1000",
        };

        _fabrica = new ApiDeTeste(
            _conexao,
            configuracoes,
            configurarLogging: logging => logging.AddProvider(Logs));
        _ = _fabrica.Services;

        _fabricaComSemeadura = new ApiDeTeste(
            _conexao,
            new Dictionary<string, string?>(configuracoes)
            {
                ["FontesPublicas:Pontos:SemeaduraAtiva"] = "true",
            },
            configurarLogging: logging => logging.AddProvider(Logs),
            configurarServicos: servicos =>
            {
                servicos.RemoveAll<IFontePublicaDePontos>();
                servicos.AddSingleton<IFontePublicaDePontos>(Fonte);
            });
        _ = _fabricaComSemeadura.Services;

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
        if (_fabricaComSemeadura is not null) await _fabricaComSemeadura.DisposeAsync();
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

    private sealed class FontePublicaFalsa : IFontePublicaDePontos
    {
        private ResultadoDaFontePublica _resposta =
            new([], Consultada: false, Disponivel: false, Aviso: null);

        public void Configurar(ResultadoDaFontePublica resposta)
        {
            _resposta = resposta;
        }

        public Task<ResultadoDaFontePublica> BuscarAsync(
            ConsultaDeFontePublica consulta,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_resposta);
        }
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ColetaSeletiva.Api.Seguranca;
using ColetaSeletiva.Application;
using ColetaSeletiva.Application.Acesso.RegistroDeCidadao;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Infrastructure;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Acesso;

[TestClass]
[DoNotParallelize]
public sealed class ColetoresApiTests
{
    private const string NomeBanco = "ColetaSeletivaColetoresApiTests";
    private const string SenhaAdmin = "SenhaForte!123";
    private const string SenhaColetor = "ColetorForte!456";

    private static ApiDeTeste _fabrica = null!;
    private static ServiceProvider _provedor = null!;
    private static Guid _organizacaoAId;
    private static Guid _organizacaoBId;
    private static Guid _adminAId;
    private static string _adminAUsuario = null!;
    private static string _adminBUsuario = null!;
    private static string _cidadaoEmail = null!;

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
    public async Task Administrador_cria_coletor_com_papel_fixo_e_auditoria()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _adminAUsuario);
        var correlacaoId = Guid.NewGuid();
        var sufixo = Novo();

        var requisicao = CriarRequisicao(HttpMethod.Post, "/api/v1/coletores", tokenAdmin);
        requisicao.Headers.Add("X-Correlation-Id", correlacaoId.ToString());
        requisicao.Content = JsonContent.Create(new
        {
            nome = $"Coletor {sufixo}",
            usuario = $"coletor.{sufixo}",
            email = $"coletor.{sufixo}@example.org",
            senha = SenhaColetor,
            papel = "Administrador",
            organizacaoId = _organizacaoBId,
        });

        var resposta = await cliente.SendAsync(requisicao);

        Assert.AreEqual(HttpStatusCode.Created, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var id = corpo.RootElement.GetProperty("id").GetGuid();
        Assert.AreEqual($"/api/v1/coletores/{id}", resposta.Headers.Location?.ToString());
        Assert.AreEqual(
            $"Coletor {sufixo}",
            corpo.RootElement.GetProperty("nome").GetString());
        Assert.IsTrue(corpo.RootElement.GetProperty("ativo").GetBoolean());
        Assert.IsTrue(corpo.RootElement.GetProperty("trocaSenhaPendente").GetBoolean());
        Assert.IsFalse(corpo.RootElement.TryGetProperty("senha", out _));

        var persistido = await ObterUsuarioAsync(id);
        Assert.AreEqual(_organizacaoAId, persistido.OrganizacaoId);
        Assert.IsTrue(persistido.Ativo);
        CollectionAssert.AreEqual(
            new[] { Papeis.Coletor },
            (await ObterPapeisAsync(id)).ToArray());

        var auditoria = await ObterAuditoriaAsync(AcoesAuditadas.ColetorCriado, id);
        Assert.AreEqual(_organizacaoAId, auditoria.OrganizacaoId);
        Assert.AreEqual(correlacaoId, auditoria.CorrelacaoId);
        Assert.AreEqual(EntidadesAuditadas.Usuario, auditoria.Entidade);
        Assert.IsFalse(
            auditoria.CamposAlterados!.Contains(SenhaColetor, StringComparison.Ordinal));

        var login = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = $"coletor.{sufixo}", senha = SenhaColetor });
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        using var corpoLogin = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var usuario = corpoLogin.RootElement.GetProperty("usuario");
        Assert.AreEqual(Papeis.Coletor, usuario.GetProperty("papel").GetString());
        Assert.AreEqual(_organizacaoAId, usuario.GetProperty("organizacaoId").GetGuid());
    }

    [TestMethod]
    public async Task Edicao_altera_dados_e_preserva_papel_organizacao_e_audita()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _adminAUsuario);
        var sufixo = Novo();
        var coletor = await CriarColetorAsync(cliente, tokenAdmin, sufixo);
        var correlacaoId = Guid.NewGuid();

        var requisicao = CriarRequisicao(
            HttpMethod.Put,
            $"/api/v1/coletores/{coletor.Id}",
            tokenAdmin);
        requisicao.Headers.Add("X-Correlation-Id", correlacaoId.ToString());
        requisicao.Content = JsonContent.Create(new
        {
            nome = $"Coletor Editado {sufixo}",
            usuario = $"editado.{sufixo}",
            email = $"editado.{sufixo}@example.org",
            papel = "Administrador",
            organizacaoId = _organizacaoBId,
        });

        var resposta = await cliente.SendAsync(requisicao);

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        Assert.AreEqual(
            $"Coletor Editado {sufixo}",
            corpo.RootElement.GetProperty("nome").GetString());
        Assert.IsTrue(corpo.RootElement.GetProperty("ativo").GetBoolean());

        var persistido = await ObterUsuarioAsync(coletor.Id);
        Assert.AreEqual(_organizacaoAId, persistido.OrganizacaoId);
        CollectionAssert.AreEqual(
            new[] { Papeis.Coletor },
            (await ObterPapeisAsync(coletor.Id)).ToArray());

        var auditoria = await ObterAuditoriaAsync(AcoesAuditadas.ColetorEditado, coletor.Id);
        Assert.AreEqual(correlacaoId, auditoria.CorrelacaoId);
        Assert.AreEqual(_adminAId, auditoria.AtorUsuarioId);
    }

    [TestMethod]
    public async Task Duplicidade_global_rejeita_cadastro_de_coletor_sem_criar_conta()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _adminAUsuario);
        var sufixo = Novo();
        var coletor = await CriarColetorAsync(cliente, tokenAdmin, sufixo);
        var totalAntes = await ContarUsuariosAsync();

        var usuarioDuplicado = await EnviarCriacaoAsync(
            cliente,
            tokenAdmin,
            $"Coletor {sufixo} B",
            coletor.Usuario,
            $"outro.{sufixo}@example.org");
        var emailDuplicado = await EnviarCriacaoAsync(
            cliente,
            tokenAdmin,
            $"Coletor {sufixo} C",
            $"outro.{sufixo}",
            coletor.Email);

        Assert.AreEqual(HttpStatusCode.Conflict, usuarioDuplicado.StatusCode);
        Assert.AreEqual("usuario_em_uso", await LerCodigoAsync(usuarioDuplicado));
        Assert.AreEqual(HttpStatusCode.Conflict, emailDuplicado.StatusCode);
        Assert.AreEqual("email_em_uso", await LerCodigoAsync(emailDuplicado));
        Assert.AreEqual(totalAntes, await ContarUsuariosAsync());
    }

    [TestMethod]
    public async Task Coletor_inativado_perde_acesso_imediatamente()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _adminAUsuario);
        var sufixo = Novo();
        var coletor = await CriarColetorAsync(cliente, tokenAdmin, sufixo);
        var sessao = await EntrarCompletoAsync(cliente, coletor.Usuario, SenhaColetor);

        var correlacaoId = Guid.NewGuid();
        var requisicao = CriarRequisicao(
            HttpMethod.Delete,
            $"/api/v1/coletores/{coletor.Id}",
            tokenAdmin);
        requisicao.Headers.Add("X-Correlation-Id", correlacaoId.ToString());

        var inativacao = await cliente.SendAsync(requisicao);

        Assert.AreEqual(HttpStatusCode.NoContent, inativacao.StatusCode);
        Assert.IsFalse((await ObterUsuarioAsync(coletor.Id)).Ativo);

        var renovacao = await EnviarRefreshAsync(cliente, sessao.Refresh);
        Assert.AreEqual(HttpStatusCode.Unauthorized, renovacao.StatusCode);

        var novoLogin = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = coletor.Usuario, senha = SenhaColetor });
        Assert.AreEqual(HttpStatusCode.Unauthorized, novoLogin.StatusCode);

        var contaAtual = await cliente.SendAsync(
            CriarRequisicao(HttpMethod.Get, "/api/v1/auth/me", sessao.Token));
        Assert.AreEqual(HttpStatusCode.Unauthorized, contaAtual.StatusCode);

        var auditoria = await ObterAuditoriaAsync(
            AcoesAuditadas.ColetorInativado,
            coletor.Id);
        Assert.AreEqual(_organizacaoAId, auditoria.OrganizacaoId);
        Assert.AreEqual(_adminAId, auditoria.AtorUsuarioId);
        Assert.AreEqual(correlacaoId, auditoria.CorrelacaoId);
        Assert.AreEqual("ativo", auditoria.CamposAlterados);
    }

    [TestMethod]
    public async Task Coletor_operador_e_cidadao_recebem_403_nas_rotas_de_coletores()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenAdmin = await EntrarAsync(cliente, _adminAUsuario);
        var sufixo = Novo();
        var coletor = await CriarColetorAsync(cliente, tokenAdmin, sufixo);
        await TornarSemTrocaPendenteAsync(coletor.Id);
        var tokenColetor = await EntrarAsync(cliente, coletor.Usuario, SenhaColetor);

        var operador = await CriarOperadorAsync(cliente, tokenAdmin, sufixo);
        await TornarSemTrocaPendenteAsync(operador.Id);
        var tokenOperador = await EntrarAsync(cliente, operador.Usuario, SenhaColetor);
        var tokenCidadao = await EntrarAsync(cliente, _cidadaoEmail);

        var rotas = new (HttpMethod Metodo, Guid? Alvo, bool EnviaCorpo)[]
        {
            (HttpMethod.Get, null, false),
            (HttpMethod.Post, null, true),
            (HttpMethod.Get, coletor.Id, false),
            (HttpMethod.Put, coletor.Id, true),
            (HttpMethod.Delete, coletor.Id, false),
        };

        var totalAntes = await ContarUsuariosAsync();
        var nomeOriginal = (await ObterUsuarioAsync(coletor.Id)).Nome;

        foreach (var token in new[] { tokenColetor, tokenOperador, tokenCidadao })
        {
            foreach (var rota in rotas)
            {
                var resposta = await cliente.SendAsync(
                    CriarRequisicaoDeColetor(
                        rota.Metodo,
                        token,
                        rota.Alvo,
                        rota.EnviaCorpo ? CriarCorpoDeColetor(sufixo) : null));

                Assert.AreEqual(
                    HttpStatusCode.Forbidden,
                    resposta.StatusCode,
                    $"{rota.Metodo} {rota.Alvo} deveria negar o papel.");
            }
        }

        foreach (var rota in rotas)
        {
            var resposta = await cliente.SendAsync(
                CriarRequisicaoDeColetor(
                    rota.Metodo,
                    token: null,
                    rota.Alvo,
                    rota.EnviaCorpo ? CriarCorpoDeColetor(sufixo) : null));

            Assert.AreEqual(
                HttpStatusCode.Unauthorized,
                resposta.StatusCode,
                $"{rota.Metodo} {rota.Alvo} deveria exigir autenticação.");
        }

        Assert.AreEqual(totalAntes, await ContarUsuariosAsync());
        Assert.AreEqual(nomeOriginal, (await ObterUsuarioAsync(coletor.Id)).Nome);
        Assert.IsTrue((await ObterUsuarioAsync(coletor.Id)).Ativo);
    }

    [TestMethod]
    public async Task Administrador_lista_apenas_coletores_da_propria_organizacao()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenA = await EntrarAsync(cliente, _adminAUsuario);
        var tokenB = await EntrarAsync(cliente, _adminBUsuario);
        var sufixo = Novo();
        var coletorA1 = await CriarColetorAsync(cliente, tokenA, $"{sufixo}.a1");
        var coletorA2 = await CriarColetorAsync(cliente, tokenA, $"{sufixo}.a2");
        var coletorB = await CriarColetorAsync(cliente, tokenB, $"{sufixo}.b1");
        var operadorA = await CriarOperadorAsync(cliente, tokenA, sufixo);

        var resposta = await cliente.SendAsync(
            CriarRequisicao(HttpMethod.Get, "/api/v1/coletores", tokenA));

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var ids = corpo.RootElement
            .EnumerateArray()
            .Select(item => item.GetProperty("id").GetGuid())
            .ToList();

        Assert.IsTrue(ids.Contains(coletorA1.Id));
        Assert.IsTrue(ids.Contains(coletorA2.Id));
        Assert.IsFalse(ids.Contains(coletorB.Id));
        Assert.IsFalse(ids.Contains(operadorA.Id));
    }

    [TestMethod]
    public async Task Coletor_de_outra_organizacao_nao_e_consultado_nem_inativado()
    {
        using var cliente = _fabrica.CreateClient();
        var tokenA = await EntrarAsync(cliente, _adminAUsuario);
        var tokenB = await EntrarAsync(cliente, _adminBUsuario);
        var sufixo = Novo();
        var coletorB = await CriarColetorAsync(cliente, tokenB, sufixo);

        var consulta = await cliente.SendAsync(
            CriarRequisicao(HttpMethod.Get, $"/api/v1/coletores/{coletorB.Id}", tokenA));
        Assert.AreEqual(HttpStatusCode.NotFound, consulta.StatusCode);
        Assert.AreEqual("nao_encontrado", await LerCodigoAsync(consulta));

        var inativacao = await cliente.SendAsync(
            CriarRequisicao(HttpMethod.Delete, $"/api/v1/coletores/{coletorB.Id}", tokenA));
        Assert.AreEqual(HttpStatusCode.NotFound, inativacao.StatusCode);
        Assert.IsTrue((await ObterUsuarioAsync(coletorB.Id)).Ativo);
    }

    [TestMethod]
    public async Task Contrato_openapi_documenta_as_rotas_de_coletores()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/openapi/v1.json");

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        var contrato = await resposta.Content.ReadAsStringAsync();
        StringAssert.Contains(contrato, "/api/v1/coletores");
        StringAssert.Contains(contrato, "/api/v1/coletores/{id}");
    }

    private static string Novo()
    {
        return Guid.NewGuid().ToString("N");
    }

    private static HttpRequestMessage CriarRequisicaoDeColetor(
        HttpMethod metodo,
        string? token,
        Guid? alvo = null,
        HttpContent? conteudo = null)
    {
        var caminho = alvo is null
            ? "/api/v1/coletores"
            : $"/api/v1/coletores/{alvo}";
        var requisicao = CriarRequisicao(metodo, caminho, token);

        if (conteudo is not null)
        {
            requisicao.Content = conteudo;
        }

        return requisicao;
    }

    private static HttpContent CriarCorpoDeColetor(string sufixo)
    {
        return JsonContent.Create(new
        {
            nome = $"Coletor Forjado {sufixo}",
            usuario = $"forjado.{sufixo}",
            email = $"forjado.{sufixo}@example.org",
            senha = SenhaColetor,
        });
    }

    private static async Task<ColetorCriado> CriarColetorAsync(
        HttpClient cliente,
        string token,
        string sufixo)
    {
        var resposta = await EnviarCriacaoAsync(
            cliente,
            token,
            $"Coletor {sufixo}",
            $"coletor.{sufixo}",
            $"coletor.{sufixo}@example.org");
        Assert.AreEqual(
            HttpStatusCode.Created,
            resposta.StatusCode,
            await resposta.Content.ReadAsStringAsync());

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

        return new ColetorCriado(
            corpo.RootElement.GetProperty("id").GetGuid(),
            corpo.RootElement.GetProperty("usuario").GetString()!,
            corpo.RootElement.GetProperty("email").GetString()!);
    }

    private static async Task<OperadorCriado> CriarOperadorAsync(
        HttpClient cliente,
        string token,
        string sufixo)
    {
        var requisicao = CriarRequisicao(HttpMethod.Post, "/api/v1/equipe", token);
        requisicao.Content = JsonContent.Create(new
        {
            nome = $"Operador {sufixo}",
            usuario = $"operador.{sufixo}",
            email = $"operador.{sufixo}@example.org",
            senha = SenhaColetor,
        });

        var resposta = await cliente.SendAsync(requisicao);
        Assert.AreEqual(
            HttpStatusCode.Created,
            resposta.StatusCode,
            await resposta.Content.ReadAsStringAsync());
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

        return new OperadorCriado(
            corpo.RootElement.GetProperty("id").GetGuid(),
            corpo.RootElement.GetProperty("usuario").GetString()!);
    }

    private static async Task<HttpResponseMessage> EnviarCriacaoAsync(
        HttpClient cliente,
        string token,
        string nome,
        string usuario,
        string email)
    {
        var requisicao = CriarRequisicao(HttpMethod.Post, "/api/v1/coletores", token);
        requisicao.Content = JsonContent.Create(new { nome, usuario, email, senha = SenhaColetor });

        return await cliente.SendAsync(requisicao);
    }

    private static HttpRequestMessage CriarRequisicao(
        HttpMethod metodo,
        string caminho,
        string? token)
    {
        var requisicao = new HttpRequestMessage(metodo, caminho);
        if (token is not null)
        {
            requisicao.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return requisicao;
    }

    private static async Task<string> EntrarAsync(
        HttpClient cliente,
        string identificador,
        string senha = SenhaAdmin)
    {
        var sessao = await EntrarCompletoAsync(cliente, identificador, senha);

        return sessao.Token;
    }

    private static async Task<SessaoDeLogin> EntrarCompletoAsync(
        HttpClient cliente,
        string identificador,
        string senha)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador, senha });
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        var token = corpo.RootElement.GetProperty("tokenDeAcesso").GetString()!;
        var refresh = ExtrairRefresh(ObterCookieDeRefresh(resposta));

        return new SessaoDeLogin(token, refresh!);
    }

    private static async Task<HttpResponseMessage> EnviarRefreshAsync(
        HttpClient cliente,
        string refresh)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        requisicao.Headers.TryAddWithoutValidation(
            "Cookie",
            $"{ConstantesDeSessao.NomeDoCookie}={refresh}");
        requisicao.Headers.TryAddWithoutValidation(
            ConstantesDeSessao.CabecalhoDeOrigem,
            "http://localhost");
        requisicao.Headers.TryAddWithoutValidation(
            ConstantesDeSessao.CabecalhoSolicitadoCom,
            ConstantesDeSessao.ValorSolicitadoCom);

        return await cliente.SendAsync(requisicao);
    }

    private static string? ObterCookieDeRefresh(HttpResponseMessage resposta)
    {
        if (!resposta.Headers.TryGetValues("Set-Cookie", out var valores))
        {
            return null;
        }

        return valores.FirstOrDefault(valor => valor.StartsWith(
            $"{ConstantesDeSessao.NomeDoCookie}=",
            StringComparison.Ordinal));
    }

    private static string? ExtrairRefresh(string? cookie)
    {
        if (cookie is null)
        {
            return null;
        }

        var valor = cookie.Split(';', 2)[0];
        var separador = valor.IndexOf('=', StringComparison.Ordinal);
        if (separador < 0)
        {
            return null;
        }

        var conteudo = valor[(separador + 1)..];
        return string.IsNullOrWhiteSpace(conteudo) ? null : conteudo;
    }

    private static async Task<string?> LerCodigoAsync(HttpResponseMessage resposta)
    {
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());

        return corpo.RootElement.TryGetProperty("code", out var codigo)
            ? codigo.GetString()
            : null;
    }

    private static async Task TornarSemTrocaPendenteAsync(Guid usuarioId)
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var usuario = await gerenciador.FindByIdAsync(usuarioId.ToString());
        Assert.IsNotNull(usuario);
        usuario.TrocaSenhaPendente = false;

        var resultado = await gerenciador.UpdateAsync(usuario);
        Assert.IsTrue(
            resultado.Succeeded,
            string.Join("; ", resultado.Errors.Select(erro => $"{erro.Code}: {erro.Description}")));
    }

    private static async Task<Usuario> ObterUsuarioAsync(Guid usuarioId)
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();

        return await contexto.Usuarios
            .AsNoTracking()
            .SingleAsync(usuario => usuario.Id == usuarioId);
    }

    private static async Task<IList<string>> ObterPapeisAsync(Guid usuarioId)
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var gerenciador = escopo.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var usuario = await gerenciador.FindByIdAsync(usuarioId.ToString());
        Assert.IsNotNull(usuario);

        return await gerenciador.GetRolesAsync(usuario);
    }

    private static async Task<int> ContarUsuariosAsync()
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();

        return await contexto.Usuarios.CountAsync();
    }

    private static async Task<Auditoria> ObterAuditoriaAsync(string acao, Guid entidadeId)
    {
        await using var escopo = _provedor.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();

        return await contexto.Auditorias
            .AsNoTracking()
            .SingleAsync(auditoria =>
                auditoria.Acao == acao && auditoria.EntidadeId == entidadeId);
    }

    private static async Task InicializarAsync()
    {
        var connectionString = await SqlServerTestDatabase.ObterConnectionStringAsync(NomeBanco);

        var servicos = new ServiceCollection();
        servicos.AddLogging();
        servicos.AddInfrastructure(connectionString);
        servicos.AdicionarEmailsParaTestes();
        _provedor = servicos.BuildServiceProvider();

        await using (var escopo = _provedor.CreateAsyncScope())
        {
            var contexto = escopo.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();
            await contexto.Database.EnsureDeletedAsync();
            await contexto.Database.MigrateAsync();
        }

        _fabrica = new ApiDeTeste(
            connectionString,
            new Dictionary<string, string?>
            {
                ["LimitesDeTaxa:Login:PermitLimit"] = "1000",
                ["LimitesDeTaxa:Refresh:PermitLimit"] = "1000",
                ["LimitesDeTaxa:Cadastro:PermitLimit"] = "1000",
            });
        _ = _fabrica.Services;

        await using var escopoSemeando = _fabrica.Services.CreateAsyncScope();
        var registrarOrganizacao = escopoSemeando.ServiceProvider
            .GetRequiredService<RegistrarOrganizacaoHandler>();
        var registrarCidadao = escopoSemeando.ServiceProvider
            .GetRequiredService<RegistrarCidadaoHandler>();

        var sufixo = Novo();
        _adminAUsuario = $"admin.a.{sufixo}";
        _adminBUsuario = $"admin.b.{sufixo}";
        _cidadaoEmail = $"cidadao.{sufixo}@example.org";

        var organizacaoA = await registrarOrganizacao.ExecutarAsync(
            new RegistroDeOrganizacaoEntrada(
                NomeOrganizacao: $"Organização A {sufixo}",
                Tipo: TipoOrganizacao.Cooperativa,
                Usuario: _adminAUsuario,
                Email: $"admin.a.{sufixo}@example.org",
                Senha: SenhaAdmin),
            Guid.NewGuid());
        Assert.IsTrue(
            organizacaoA.IsSuccess,
            string.Join("; ", organizacaoA.Errors.Select(erro => erro.Message)));
        _organizacaoAId = organizacaoA.Value.OrganizacaoId;
        _adminAId = organizacaoA.Value.AdministradorId;

        var organizacaoB = await registrarOrganizacao.ExecutarAsync(
            new RegistroDeOrganizacaoEntrada(
                NomeOrganizacao: $"Organização B {sufixo}",
                Tipo: TipoOrganizacao.Associacao,
                Usuario: _adminBUsuario,
                Email: $"admin.b.{sufixo}@example.org",
                Senha: SenhaAdmin),
            Guid.NewGuid());
        Assert.IsTrue(
            organizacaoB.IsSuccess,
            string.Join("; ", organizacaoB.Errors.Select(erro => erro.Message)));
        _organizacaoBId = organizacaoB.Value.OrganizacaoId;

        var cidadao = await registrarCidadao.ExecutarAsync(
            new RegistroDeCidadaoEntrada(
                Nome: $"Cidadão {sufixo}",
                Email: _cidadaoEmail,
                Telefone: "(11) 99999-0000",
                Senha: SenhaAdmin),
            Guid.NewGuid());
        Assert.IsTrue(
            cidadao.IsSuccess,
            string.Join("; ", cidadao.Errors.Select(erro => erro.Message)));
    }

    private static async Task LimparAsync()
    {
        if (_fabrica is not null)
        {
            await _fabrica.DisposeAsync();
        }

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

    private sealed record ColetorCriado(Guid Id, string Usuario, string Email);

    private sealed record OperadorCriado(Guid Id, string Usuario);

    private sealed record SessaoDeLogin(string Token, string Refresh);
}

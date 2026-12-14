using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ColetaSeletiva.Application;
using ColetaSeletiva.Application.Acesso.RegistroDeCidadao;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Infrastructure;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Acesso;

[TestClass]
[DoNotParallelize]
public sealed class ContaExclusaoETotpApiTests
{
    private const string NomeBanco = "ColetaSeletivaContaExclusaoETotpApiTests";
    private const string Senha = "SenhaForte!123";

    private static ApiDeTeste _fabrica = null!;
    private static string _adminEmail = null!;
    private static string _cidadaoEmail = null!;
    private static string? _adminTotpSegredo;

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
    public async Task Habilitar_totp_para_organizacao_retorna_segredo_e_uri()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _adminEmail);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/conta/segundo-fator/habilitar",
            token);

        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);
        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        Assert.IsFalse(string.IsNullOrWhiteSpace(corpo.RootElement.GetProperty("segredo").GetString()));
        Assert.IsTrue(corpo.RootElement.GetProperty("uriDeProvisionamento").GetString()!
            .StartsWith("otpauth://", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task Confirmacao_com_codigo_invalido_nao_ativa_totp()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _adminEmail);

        await EnviarAsync(cliente, HttpMethod.Post, "/api/v1/conta/segundo-fator/habilitar", token);

        var confirmacao = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/conta/segundo-fator/confirmar",
            token,
            new { codigo = "000000" });

        Console.WriteLine("CONFIRM INVALID STATUS: " + confirmacao.StatusCode);
        Console.WriteLine("CONFIRM INVALID BODY: " + await confirmacao.Content.ReadAsStringAsync());
        Assert.AreEqual(HttpStatusCode.BadRequest, confirmacao.StatusCode, await confirmacao.Content.ReadAsStringAsync());
    }

    [TestMethod]
    public async Task Cidadao_nao_habilita_totp()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _cidadaoEmail);

        var resposta = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/conta/segundo-fator/habilitar",
            token);

        Assert.AreEqual(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [TestMethod]
    public async Task Fluxo_totp_completo_ativa_e_exige_segundo_fator_no_login()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _adminEmail);

        var habilitar = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/conta/segundo-fator/habilitar",
            token);
        Assert.AreEqual(HttpStatusCode.OK, habilitar.StatusCode);

        using var corpoHabilitar = JsonDocument.Parse(await habilitar.Content.ReadAsStringAsync());
        var segredo = corpoHabilitar.RootElement.GetProperty("segredo").GetString()!;
        _adminTotpSegredo = segredo;

        var codigo = GerarCodigoTotp(segredo);

        var confirmacao = await EnviarAsync(
            cliente,
            HttpMethod.Post,
            "/api/v1/conta/segundo-fator/confirmar",
            token,
            new { codigo });
        Assert.AreEqual(HttpStatusCode.OK, confirmacao.StatusCode);

        using var corpoConfirmacao = JsonDocument.Parse(await confirmacao.Content.ReadAsStringAsync());
        var codigos = corpoConfirmacao.RootElement.GetProperty("codigosRecuperacao").EnumerateArray().ToList();
        Assert.AreEqual(10, codigos.Count);

        var semSegundoFator = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = _adminEmail, senha = Senha });
        Assert.AreEqual(HttpStatusCode.Unauthorized, semSegundoFator.StatusCode);
        using (var corpoLogin = JsonDocument.Parse(await semSegundoFator.Content.ReadAsStringAsync()))
        {
            Assert.AreEqual("Segundo fator necessário.", corpoLogin.RootElement.GetProperty("title").GetString());
        }

        var codigoLogin = GerarCodigoTotp(segredo);
        var comSegundoFator = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = _adminEmail, senha = Senha, codigo = codigoLogin });
        Assert.AreEqual(HttpStatusCode.OK, comSegundoFator.StatusCode);
    }

    [TestMethod]
    public async Task Exclusao_de_conta_por_organizacao_retorna_forbidden()
    {
        using var cliente = _fabrica.CreateClient();
        string token;
        if (_adminTotpSegredo is not null)
        {
            var codigo = GerarCodigoTotp(_adminTotpSegredo);
            var login = await cliente.PostAsJsonAsync(
                "/api/v1/auth/login",
                new { identificador = _adminEmail, senha = Senha, codigo });
            Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
            using var corpo = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
            token = corpo.RootElement.GetProperty("tokenDeAcesso").GetString()!;
        }
        else
        {
            token = await EntrarAsync(cliente, _adminEmail);
        }

        var exclusao = await EnviarAsync(cliente, HttpMethod.Delete, "/api/v1/conta", token);
        Assert.AreEqual(HttpStatusCode.Forbidden, exclusao.StatusCode);
    }

    [TestMethod]
    public async Task Exclusao_de_conta_de_cidadao_retorna_no_content()
    {
        using var cliente = _fabrica.CreateClient();
        var token = await EntrarAsync(cliente, _cidadaoEmail);

        var exclusao = await EnviarAsync(cliente, HttpMethod.Delete, "/api/v1/conta", token);
        Assert.AreEqual(HttpStatusCode.NoContent, exclusao.StatusCode);

        var novoLogin = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador = _cidadaoEmail, senha = Senha });
        Assert.AreEqual(HttpStatusCode.Unauthorized, novoLogin.StatusCode);
    }

    private static async Task<string> EntrarAsync(HttpClient cliente, string identificador)
    {
        var resposta = await cliente.PostAsJsonAsync(
            "/api/v1/auth/login",
            new { identificador, senha = Senha });
        Assert.AreEqual(HttpStatusCode.OK, resposta.StatusCode);

        using var corpo = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
        return corpo.RootElement.GetProperty("tokenDeAcesso").GetString()!;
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

    private static string GerarCodigoTotp(string segredo)
    {
        var chave = DecodificarBase32(segredo);
        var contador = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        var contadorBytes = BitConverter.GetBytes(contador);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(contadorBytes);
        }

        using var hmac = new HMACSHA1(chave);
        var hash = hmac.ComputeHash(contadorBytes);
        var deslocamento = hash[^1] & 0x0F;
        var codigo = ((hash[deslocamento] & 0x7F) << 24)
            | ((hash[deslocamento + 1] & 0xFF) << 16)
            | ((hash[deslocamento + 2] & 0xFF) << 8)
            | (hash[deslocamento + 3] & 0xFF);

        return (codigo % 1_000_000).ToString("D6");
    }

    private static byte[] DecodificarBase32(string entrada)
    {
        const string alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var texto = entrada.Trim().Replace(" ", "").ToUpperInvariant().TrimEnd('=');
        var bits = new List<bool>();

        foreach (var caractere in texto)
        {
            var indice = alfabeto.IndexOf(caractere);
            if (indice < 0)
            {
                throw new FormatException("Segredo Base32 inválido.");
            }

            for (var i = 4; i >= 0; i--)
            {
                bits.Add((indice & (1 << i)) != 0);
            }
        }

        var bytes = new byte[bits.Count / 8];
        for (var i = 0; i < bytes.Length; i++)
        {
            byte valor = 0;
            for (var j = 0; j < 8; j++)
            {
                valor = (byte)((valor << 1) | (bits[i * 8 + j] ? 1 : 0));
            }

            bytes[i] = valor;
        }

        return bytes;
    }

    private static async Task InicializarAsync()
    {
        var connectionString = await SqlServerTestDatabase.ObterConnectionStringAsync(NomeBanco);

        var servicosMigracao = new ServiceCollection();
        servicosMigracao.AddLogging();
        servicosMigracao.AddInfrastructure(connectionString);
        var provedorMigracao = servicosMigracao.BuildServiceProvider();

        await using (var escopoMigracao = provedorMigracao.CreateAsyncScope())
        {
            var contexto = escopoMigracao.ServiceProvider.GetRequiredService<ColetaSeletivaDbContext>();
            await contexto.Database.EnsureDeletedAsync();
            await contexto.Database.MigrateAsync();
        }

        await provedorMigracao.DisposeAsync();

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

        var sufixo = Guid.NewGuid().ToString("N");
        _adminEmail = $"admin.{sufixo}@example.org";
        _cidadaoEmail = $"cidadao.{sufixo}@example.org";

        var organizacao = await registrarOrganizacao.ExecutarAsync(
            new RegistroDeOrganizacaoEntrada(
                NomeOrganizacao: $"Organização {sufixo}",
                Tipo: TipoOrganizacao.Cooperativa,
                Usuario: _adminEmail,
                Email: _adminEmail,
                Senha: Senha),
            Guid.NewGuid());
        Assert.IsTrue(
            organizacao.IsSuccess,
            string.Join("; ", organizacao.Errors.Select(erro => erro.Message)));

        var cidadao = await registrarCidadao.ExecutarAsync(
            new RegistroDeCidadaoEntrada(
                Nome: $"Cidadão {sufixo}",
                Email: _cidadaoEmail,
                Telefone: "(11) 99999-0000",
                Senha: Senha),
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
    }
}

using System.Text;
using ColetaSeletiva.Application.Acesso.Sessao;
using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Infrastructure.Seguranca;

namespace ColetaSeletiva.Api.Configuration;

/// <summary>
/// Valida a configuração mínima de segurança antes de a API começar a ouvir.
/// Nenhuma mensagem inclui o valor das credenciais.
/// </summary>
public static class StartupConfiguration
{
    public const string ConnectionStringName = "ColetaSeletiva";
    public const int MinimumJwtSigningKeyBytes = 32;

    private const string JwtSectionName = "Jwt";
    private const string LimitesDeTaxaSectionName = "LimitesDeTaxa";
    private const string FontesPublicasSectionName = "FontesPublicas:Pontos";
    private const string NiveisSectionName = "Pontos:Niveis";
    private const string FotosSectionName = "Fotos";

    public static void Validate(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        ValidateConnectionString(configuration);

        var jwt = configuration.GetSection(JwtSectionName);

        RequireValue(jwt, "Issuer", "Jwt__Issuer");
        RequireValue(jwt, "Audience", "Jwt__Audience");
        ValidateSigningKey(jwt);
        ValidateOrigemPermitida(configuration);
        _ = CriarConfiguracaoDeLimitesDeTaxa(configuration);
        _ = CriarOpcoesDaFontePublica(configuration);
        _ = CriarOpcoesDeFotos(configuration);

        // Faixa inválida impede a inicialização e nenhuma faixa inconsistente é gravada
        // (RF-07; RN-04; DT-46).
        _ = CriarConfiguracaoDeNiveis(configuration);
    }

    public static JwtSettings CriarJwtSettings(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        Validate(configuration);

        var jwt = configuration.GetSection(JwtSectionName);

        return new JwtSettings(
            issuer: jwt["Issuer"]!,
            audience: jwt["Audience"]!,
            signingKey: jwt["SigningKey"]!);
    }

    public static ConfiguracaoDeSessao CriarConfiguracaoDeSessao(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var minutosDoToken = configuration.GetValue("Sessao:AccessTokenMinutos", 15);
        var diasDoRefresh = configuration.GetValue("Sessao:RefreshTokenDias", 7);

        if (minutosDoToken <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Sessao:AccessTokenMinutos' deve ser positiva.");
        }

        if (diasDoRefresh <= 0)
        {
            throw new InvalidOperationException(
                "A configuração 'Sessao:RefreshTokenDias' deve ser positiva.");
        }

        var validadeDoToken = TimeSpan.FromMinutes(minutosDoToken);
        var validadeDoRefresh = TimeSpan.FromDays(diasDoRefresh);

        if (validadeDoRefresh <= validadeDoToken)
        {
            throw new InvalidOperationException(
                "A validade do refresh deve ser maior que a validade do token de acesso.");
        }

        return new ConfiguracaoDeSessao(validadeDoToken, validadeDoRefresh);
    }

    /// <summary>
    /// Lê a configuração da fonte pública de pontos. Desligada por padrão fora do
    /// ambiente em que os endpoints públicos do OpenStreetMap estão liberados.
    /// </summary>
    public static OpcoesDaFontePublica CriarOpcoesDaFontePublica(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var secao = configuration.GetSection(FontesPublicasSectionName);
        var padrao = new OpcoesDaFontePublica();

        return new OpcoesDaFontePublica(
            Ativa: secao.GetValue("Ativa", padrao.Ativa),
            SemeaduraAtiva: secao.GetValue("SemeaduraAtiva", padrao.SemeaduraAtiva),
            UrlDoOverpass: secao["UrlDoOverpass"] ?? padrao.UrlDoOverpass,
            UrlDoNominatim: secao["UrlDoNominatim"] ?? padrao.UrlDoNominatim,
            EmailDeContato: secao["EmailDeContato"] ?? padrao.EmailDeContato,
            TimeoutSegundos: secao.GetValue("TimeoutSegundos", padrao.TimeoutSegundos),
            MinutosDeCache: secao.GetValue("MinutosDeCache", padrao.MinutosDeCache),
            MinutosDeCacheDoMunicipio: secao.GetValue(
                "MinutosDeCacheDoMunicipio",
                padrao.MinutosDeCacheDoMunicipio),
            MaximoDePontos: secao.GetValue("MaximoDePontos", padrao.MaximoDePontos));
    }

    /// <summary>
    /// Lê a pasta e os limites de foto. A pasta deve ficar fora de <c>wwwroot</c> e os
    /// limites são validados antes de a API começar a ouvir (RF-09; DT-48).
    /// </summary>
    public static OpcoesDeFotos CriarOpcoesDeFotos(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var secao = configuration.GetSection(FotosSectionName);
        var padrao = new OpcoesDeFotos();

        var opcoes = new OpcoesDeFotos
        {
            Pasta = secao["Pasta"] ?? padrao.Pasta,
            QuantidadeMaximaPorPonto = secao.GetValue(
                "QuantidadeMaximaPorPonto",
                padrao.QuantidadeMaximaPorPonto),
            TamanhoMaximoEmBytes = secao.GetValue(
                "TamanhoMaximoEmBytes",
                padrao.TamanhoMaximoEmBytes),
            LarguraMaxima = secao.GetValue("LarguraMaxima", padrao.LarguraMaxima),
            AlturaMaxima = secao.GetValue("AlturaMaxima", padrao.AlturaMaxima),
            LadoMinimo = secao.GetValue("LadoMinimo", padrao.LadoMinimo),
        };

        opcoes.Validar();

        return opcoes;
    }

    /// <summary>
    /// Lê as faixas de nível semeadas pela plataforma. A lista vazia é válida e significa
    /// que nenhuma faixa é semeada; os valores nunca ficam fixos no código (RF-07; DT-46).
    /// </summary>
    public static ConfiguracaoDeNiveis CriarConfiguracaoDeNiveis(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var faixas = configuration
            .GetSection(NiveisSectionName)
            .GetChildren()
            .Select(filho => new FaixaDeNivelConfigurada(
                Nome: filho["Nome"]?.Trim() ?? string.Empty,
                PontosMinimos: filho.GetValue("PontosMinimos", -1)))
            .ToList();

        var configuracao = new ConfiguracaoDeNiveis(faixas);
        configuracao.Validar();

        return configuracao;
    }

    public static ConfiguracaoDeLimitesDeTaxa CriarConfiguracaoDeLimitesDeTaxa(
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return new ConfiguracaoDeLimitesDeTaxa(
            Login: LerLimiteDeTaxa(configuration, "Login", padraoDeTentativas: 5),
            Refresh: LerLimiteDeTaxa(configuration, "Refresh", padraoDeTentativas: 30),
            Cadastro: LerLimiteDeTaxa(configuration, "Cadastro", padraoDeTentativas: 5),
            ConsultaPublica: LerLimiteDeTaxa(configuration, "ConsultaPublica", padraoDeTentativas: 60),
            Identificacao: LerLimiteDeTaxa(configuration, "Identificacao", padraoDeTentativas: 30));
    }

    private static ConfiguracaoDeLimiteDeTaxa LerLimiteDeTaxa(
        IConfiguration configuration,
        string rota,
        int padraoDeTentativas)
    {
        var secao = configuration.GetSection($"{LimitesDeTaxaSectionName}:{rota}");
        var tentativas = secao.GetValue("PermitLimit", padraoDeTentativas);
        var segundos = secao.GetValue("WindowSeconds", 60);

        if (tentativas <= 0)
        {
            throw new InvalidOperationException(
                $"A configuração 'LimitesDeTaxa:{rota}:PermitLimit' deve ser positiva.");
        }

        if (segundos <= 0)
        {
            throw new InvalidOperationException(
                $"A configuração 'LimitesDeTaxa:{rota}:WindowSeconds' deve ser positiva.");
        }

        return new ConfiguracaoDeLimiteDeTaxa(tentativas, segundos);
    }

    private static void ValidateConnectionString(IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(configuration.GetConnectionString(ConnectionStringName)))
        {
            throw new InvalidOperationException(
                $"A connection string '{ConnectionStringName}' é obrigatória. "
                + "Configure-a com user-secrets no desenvolvimento ou com a variável de ambiente "
                + "'ConnectionStrings__ColetaSeletiva'.");
        }
    }

    private static void ValidateSigningKey(IConfigurationSection jwt)
    {
        RequireValue(jwt, "SigningKey", "Jwt__SigningKey");

        var signingKey = jwt["SigningKey"];
        if (Encoding.UTF8.GetByteCount(signingKey!) < MinimumJwtSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"A configuração 'Jwt:SigningKey' deve ter pelo menos {MinimumJwtSigningKeyBytes} bytes.");
        }
    }

    private static void ValidateOrigemPermitida(IConfiguration configuration)
    {
        var origem = configuration["Sessao:OrigemPermitida"];
        if (string.IsNullOrWhiteSpace(origem))
        {
            return;
        }

        if (!Uri.TryCreate(origem, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException(
                "A configuração 'Sessao:OrigemPermitida' deve ser uma URL absoluta http ou https.");
        }
    }

    private static void RequireValue(IConfigurationSection section, string key, string environmentVariable)
    {
        if (string.IsNullOrWhiteSpace(section[key]))
        {
            throw new InvalidOperationException(
                $"A configuração 'Jwt:{key}' é obrigatória. "
                + $"Defina-a em appsettings ou na variável de ambiente '{environmentVariable}'.");
        }
    }
}

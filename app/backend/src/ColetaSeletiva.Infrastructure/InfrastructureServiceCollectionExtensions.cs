using ColetaSeletiva.Application.Acesso;
using ColetaSeletiva.Application.Acesso.ExclusaoDeConta;
using ColetaSeletiva.Application.Acesso.SegundoFator;
using ColetaSeletiva.Application.Acesso.Coletores;
using ColetaSeletiva.Application.Acesso.Equipe;
using ColetaSeletiva.Application.Acesso.PerfilDoCidadao;
using ColetaSeletiva.Application.Acesso.Sessao;
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Catalogo;
using ColetaSeletiva.Application.Coletor;
using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Application.Impacto;
using ColetaSeletiva.Application.Plataforma;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Retiradas;
using ColetaSeletiva.Application.Rotas;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Infrastructure.Acesso;
using ColetaSeletiva.Infrastructure.AuditoriaDeEventos;
using ColetaSeletiva.Infrastructure.Catalogo;
using ColetaSeletiva.Infrastructure.Coletor;
using ColetaSeletiva.Infrastructure.ConsultaPublica;
using ColetaSeletiva.Infrastructure.Fotos;
using ColetaSeletiva.Infrastructure.FontesPublicas;
using ColetaSeletiva.Infrastructure.Impacto;
using ColetaSeletiva.Infrastructure.Importacao;
using ColetaSeletiva.Infrastructure.Perfis;
using ColetaSeletiva.Infrastructure.Pontos;
using ColetaSeletiva.Infrastructure.Retiradas;
using ColetaSeletiva.Infrastructure.Rotas;
using ColetaSeletiva.Infrastructure.Relatorios;
using ColetaSeletiva.Infrastructure.Volumes;
using ColetaSeletiva.Infrastructure.Notificacoes;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Seguranca;
using ColetaSeletiva.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString,
        OpcoesDaFontePublica? opcoesDaFontePublica = null,
        OpcoesDeFotos? opcoesDeFotos = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddFontesPublicasDePontos(opcoesDaFontePublica ?? new OpcoesDaFontePublica());

        var fotos = opcoesDeFotos ?? new OpcoesDeFotos();
        fotos.Validar();
        services.AddSingleton(fotos);
        services.AddSingleton<IValidadorDeImagem, ValidadorDeImagemComSkia>();
        services.AddSingleton<IArmazenamentoDeFotos, ArmazenamentoDeFotosEmPasta>();
        services.AddScoped<IFotosDePontos, FotosDePontosService>();

        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(provedor =>
            provedor.GetRequiredService<TenantContext>());

        services.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();
        services.AddScoped<IRegistroDeOrganizacoes, RegistroDeOrganizacoes>();
        services.AddScoped<UnicidadeDeContas>();
        services.AddScoped<ICadastroDeContas, CadastroDeContas>();
        services.AddScoped<IGerenciamentoDeEquipe, GerenciamentoDeEquipe>();
        services.AddScoped<IGerenciamentoDeColetores, GerenciamentoDeColetores>();
        services.AddScoped<IDeteccaoDeAcessoCruzado, DeteccaoDeAcessoCruzado>();
        services.AddScoped<IPerfilDeCidadao, PerfilDeCidadao>();
        services.AddScoped<IRegistroDeAuditoria, RegistroDeAuditoria>();
        services.AddScoped<ICatalogoDeResiduos, CatalogoDeResiduos>();
        services.AddScoped<ICatalogoDeMunicipios, CatalogoDeMunicipios>();
        services.AddScoped<IPerfilDaOrganizacao, PerfilDaOrganizacaoService>();
        services.AddScoped<IPontosDeColeta, PontosDeColetaService>();
        services.AddScoped<ICuradoriaDeCandidatos, CuradoriaDeCandidatosService>();
        services.AddSingleton<IImportadorDePontos, ImportadorDePontos>();
        services.AddScoped<ILotesImportacao, LotesImportacaoService>();
        services.AddScoped<ISemeaduraDePontosPublicos, SemeaduraDePontosPublicosService>();
        services.AddScoped<IRetiradas, RetiradasService>();
        services.AddScoped<IRotas, RotasService>();
        services.AddScoped<ISincronizacaoDeExecucoes, SincronizacaoDeExecucoes>();
        services.AddScoped<IDisponibilidadeDeRetirada, DisponibilidadeDeRetiradaService>();
        services.AddScoped<IVolumes, VolumesService>();
        services.AddScoped<ICreditosDePontos, CreditosDePontos>();
        services.AddScoped<IExtratoDePontos, ExtratoDePontosService>();
        services.AddScoped<IFatoresDePontos, FatoresDePontosService>();
        services.AddScoped<ICodigosDeCidadao, CodigosDeCidadaoService>();
        services.AddScoped<IPainelDeVolumes, PainelDeVolumesService>();
        services.AddScoped<INotificacoes, NotificacoesService>();
        services.AddScoped<IConsultaPublicaDePontos, ConsultaPublicaDePontos>();
        services.AddScoped<IFatoresDeImpacto, FatoresDeImpactoService>();
        services.AddScoped<IImpactoAmbiental, ImpactoAmbientalService>();
        services.AddScoped<OrganizacoesPublicasService>();
        services.AddScoped<IOrganizacoesPublicas>(provedor =>
            provedor.GetRequiredService<OrganizacoesPublicasService>());
        services.AddScoped<IPublicacaoDeImpacto>(provedor =>
            provedor.GetRequiredService<OrganizacoesPublicasService>());
        services.AddScoped<IVerificacoesDeOrganizacoes, VerificacoesDeOrganizacoesService>();
        services.AddScoped<IAutenticacaoDeContas, AutenticacaoDeContas>();
        services.AddScoped<IExclusaoDeConta, ExclusaoDeContaService>();
        services.AddScoped<ISegundoFatorDeContas, SegundoFatorService>();
        services.AddScoped<IAlteracaoDeSenha, AlteracaoDeSenha>();
        services.AddScoped<IRepositorioDeRefreshTokens, RepositorioDeRefreshTokens>();
        services.AddSingleton<IGeradorDeTokenDeAcesso, GeradorDeTokenDeAcesso>();

        services.AddDbContext<ColetaSeletivaDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlServer => sqlServer.UseNetTopologySuite()));

        services
            .AddIdentityCore<Usuario>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 6;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ColetaSeletivaDbContext>()
            .AddTokenProvider<AuthenticatorTokenProvider<Usuario>>("Authenticator");

        return services;
    }
}

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ColetaSeletiva.Application.Acesso.RegistroDeCidadao;
using ColetaSeletiva.Application.Acesso.RegistroDeOrganizacao;
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Persistencia;
using ColetaSeletiva.Infrastructure.Tenancy;
using ColetaSeletiva.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ColetaSeletiva.IntegrationTests.Retiradas;

/// <summary>
/// Fluxos de retirada, volumes, painel, CSV e notificações (RF-10–RF-20; CA-06–CA-10).
/// Os testes compartilham um banco SQL Server real e limpam as solicitações abertas
/// antes de cada cenário para não esbarrar no limite por cidadão.
/// </summary>
[TestClass]
[DoNotParallelize]
public sealed class RetiradasVolumesApiTests
{
    private const string NomeBanco = "ColetaSeletivaRetiradasVolumesApiTests";
    private const string Senha = "SenhaForte!123";
    private const int MunicipioGoiania = 5208707;

    private static readonly DateTimeOffset Agora =
        new(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

    private static readonly TimeZoneInfo FusoDeSaoPaulo =
        TimeZoneInfo.FindSystemTimeZoneByI
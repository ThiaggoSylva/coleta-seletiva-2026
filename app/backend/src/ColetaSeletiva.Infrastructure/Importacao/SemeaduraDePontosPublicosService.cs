using System.Security.Cryptography;
using System.Text;
using ColetaSeletiva.Application.ConsultaPublica;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using FluentResults;

namespace ColetaSeletiva.Infrastructure.Importacao;

public sealed class SemeaduraDePontosPublicosService : ISemeaduraDePontosPublicos
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly TimeProvider _relogio;
    private readonly IFontePublicaDePontos _fonte;
    private readonly OpcoesDaFontePublica _opcoes;
    private readonly ILotesImportacao _lotes;

    public SemeaduraDePontosPublicosService(
        ColetaSeletivaDbContext dbContext,
        TimeProvider relogio,
        IFontePublicaDePontos fonte,
        OpcoesDaFontePublica opcoes,
        ILotesImportacao lotes)
    {
        _dbContext = dbContext;
        _relogio = relogio;
        _fonte = fonte;
        _opcoes = opcoes;
        _lotes = lotes;
    }

    public async Task<Result<SemeaduraDePontosPublicosResultado>> SemearAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        SemearPontosPublicosEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (!_opcoes.SemeaduraAtiva)
        {
            return Result.Fail<SemeaduraDePontosPublicosResultado>(
                new ErroNaoEncontrado("Semeadura por fonte pública desabilitada."));
        }

        string? nomeDoMunicipio = null;
        string? uf = null;

        if (entrada.MunicipioId is int municipioId)
        {
            var municipio = await _dbContext.Municipios
                .AsNoTracking()
                .Where(m => m.Id == municipioId)
                .Select(m => new { m.Nome, m.Uf })
                .FirstOrDefaultAsync(cancellationToken);

            if (municipio is null)
            {
                return Result.Fail<SemeaduraDePontosPublicosResultado>(
                    new ErroDeValidacao("municipioId", "Município não encontrado."));
            }

            nomeDoMunicipio = municipio.Nome;
            uf = municipio.Uf;
        }

        if (nomeDoMunicipio is null && entrada.Latitude is null)
        {
            return Result.Fail<SemeaduraDePontosPublicosResultado>(
                new ErroDeValidacao("recorte", "Informe município ou coordenadas para o recorte."));
        }

        var consulta = new ConsultaDeFontePublica(
            MunicipioNome: nomeDoMunicipio,
            Uf: uf,
            Latitude: entrada.Latitude,
            Longitude: entrada.Longitude,
            RaioKm: entrada.RaioKm,
            CodigosDeTipos: entrada.CodigosDeTipos,
            MaximoDePontos: entrada.MaximoDePontos <= 0 ? _opcoes.LimiteDePontos : entrada.MaximoDePontos);

        var resultadoDaFonte = await _fonte.BuscarAsync(consulta, cancellationToken);

        var linhas = new List<LinhaDeImportacao>();
        string? avisos = null;

        if (resultadoDaFonte.Disponivel)
        {
            foreach (var ponto in resultadoDaFonte.Pontos)
            {
                var tipos = ponto.CodigosDeTipos.Count > 0
                    ? (IReadOnlyList<string>)ponto.CodigosDeTipos.ToList()
                    : new List<string>();

                var observacoes = string.IsNullOrWhiteSpace(ponto.HorarioLivre)
                    ? null
                    : $"Horário informado na fonte: {ponto.HorarioLivre}";

                linhas.Add(new LinhaDeImportacao(
                    NumeroDaLinha: linhas.Count + 2,
                    Nome: ponto.Nome,
                    Municipio: nomeDoMunicipio,
                    Uf: uf,
                    Bairro: ponto.Bairro,
                    Rua: ponto.Rua,
                    Numero: null,
                    Complemento: null,
                    Cep: null,
                    Latitude: ponto.Latitude,
                    Longitude: ponto.Longitude,
                    Observacoes: observacoes,
                    Tipos: tipos,
                    IdentificadorNaOrigem: ponto.Identificador,
                    HorariosLidos: ponto.HorarioLivre,
                    Atribuicao: ponto.Atribuicao,
                    Erros: []));
            }

            if (linhas.Count == 0)
            {
                avisos = resultadoDaFonte.Aviso;
            }
        }
        else
        {
            avisos = resultadoDaFonte.Aviso
                ?? "Fonte pública indisponível; nenhum candidato criado.";
        }

        var hash = CalcularHash(entrada, nomeDoMunicipio, uf);
        var nomeDoLote = string.IsNullOrWhiteSpace(nomeDoMunicipio)
            ? "Semeadura fonte pública"
            : $"Semeadura fonte pública — {nomeDoMunicipio}/{uf}";

        var resultadoDaLeitura = new ResultadoDaImportacao(linhas, []);

        var resultadoDoLote = await _lotes.ImportarAsync(
            organizacaoId,
            atorUsuarioId,
            FonteImportacao.FontePublica,
            nomeDoLote,
            0,
            hash,
            resultadoDaLeitura,
            avisos,
            cancellationToken);

        return Result.Ok(new SemeaduraDePontosPublicosResultado(
            LoteImportacaoId: resultadoDoLote.LoteImportacaoId,
            TotalLinhas: resultadoDoLote.TotalLinhas,
            CandidatosCriados: resultadoDoLote.CandidatosCriados,
            Duplicados: resultadoDoLote.Duplicados,
            ComPendenciaDeTipo: resultadoDoLote.ComPendenciaDeTipo,
            LoteJaExistente: resultadoDoLote.LoteJaExistente,
            Aviso: avisos));
    }

    private static string CalcularHash(SemearPontosPublicosEntrada entrada, string? municipio, string? uf)
    {
        var composicao = string.Create(
            System.Globalization.CultureInfo.InvariantCulture,
            $"mun={municipio};uf={uf};lat={entrada.Latitude};lon={entrada.Longitude};raio={entrada.RaioKm};tipos={string.Join(',', entrada.CodigosDeTipos ?? [])};max={entrada.MaximoDePontos}");

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(composicao));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
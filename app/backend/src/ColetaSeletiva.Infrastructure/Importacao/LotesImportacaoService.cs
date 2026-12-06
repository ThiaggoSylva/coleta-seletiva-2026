using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure.Persistencia;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Importacao;

public sealed class LotesImportacaoService : ILotesImportacao
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly TimeProvider _relogio;

    public LotesImportacaoService(ColetaSeletivaDbContext dbContext, TimeProvider relogio)
    {
        _dbContext = dbContext;
        _relogio = relogio;
    }

    public async Task<ResultadoDoLote> ImportarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        FonteImportacao fonte,
        string nomeDoArquivo,
        long tamanhoBytes,
        string hashDoArquivo,
        ResultadoDaImportacao resultadoDaLeitura,
        string? avisos = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(resultadoDaLeitura);

        var existente = await _dbContext.LotesImportacao
            .AsNoTracking()
            .FirstOrDefaultAsync(
                lote => lote.OrganizacaoId == organizacaoId && lote.Hash == hashDoArquivo,
                cancellationToken);

        if (existente is not null)
        {
            return new ResultadoDoLote(
                LoteImportacaoId: existente.Id,
                TotalLinhas: existente.TotalLinhas,
                CandidatosCriados: existente.CandidatosCriados,
                Duplicados: existente.Duplicados,
                ComPendenciaDeTipo: existente.ComPendenciaDeTipo,
                LoteJaExistente: true);
        }

        var agora = _relogio.GetUtcNow();

        var tiposHabilitados = await (
            from vinculo in _dbContext.OrganizacaoTipos.AsNoTracking()
            join tipo in _dbContext.TiposResiduo.AsNoTracking()
                on vinculo.TipoResiduoId equals tipo.Id
            where vinculo.OrganizacaoId == organizacaoId
            select tipo)
            .ToListAsync(cancellationToken);

        var candidatosExistentes = await _dbContext.PontosImportados
            .AsNoTracking()
            .Where(c => c.OrganizacaoId == organizacaoId)
            .ToListAsync(cancellationToken);

        // Primeira passagem: classifica cada linha e monta a lista de candidatos a criar.
        var aCriar = new List<(LinhaDeImportacao Linha, bool PendenciaDeTipo)>();
        var duplicados = 0;

        foreach (var linha in resultadoDaLeitura.Linhas)
        {
            var nomeNormalizado = Normalizar(linha.Nome ?? string.Empty);
            var endereco = MontarEndereco(linha);
            var enderecoNormalizado = Normalizar(endereco ?? string.Empty);

            var duplicadoExistente = candidatosExistentes.FirstOrDefault(c =>
                (!string.IsNullOrWhiteSpace(linha.IdentificadorNaOrigem)
                    && c.IdentificadorNaFonte == linha.IdentificadorNaOrigem
                    && c.Fonte == fonte)
                || (c.NomeNormalizado == nomeNormalizado
                    && DistanciaMetros(c.Latitude, c.Longitude, linha.Latitude ?? 0, linha.Longitude ?? 0) <= 50
                    && (string.Equals(c.NomeNormalizado, nomeNormalizado, StringComparison.Ordinal)
                        || string.Equals(c.EnderecoNormalizado, enderecoNormalizado, StringComparison.Ordinal))));

            if (duplicadoExistente is not null)
            {
                duplicados++;
                continue;
            }

            var pendenciaDeTipo = false;
            if (linha.Tipos.Count > 0)
            {
                foreach (var tipoLido in linha.Tipos)
                {
                    if (ResolverTipo(tiposHabilitados, tipoLido) is null)
                    {
                        pendenciaDeTipo = true;
                        break;
                    }
                }
            }
            else
            {
                pendenciaDeTipo = true;
            }

            aCriar.Add((linha, pendenciaDeTipo));
        }

        var candidatosCriados = aCriar.Count;
        var comPendencia = aCriar.Count(x => x.PendenciaDeTipo);

        // Cria o lote com as contagens finais.
        var lote = LoteImportacao.Criar(
            fonte: fonte,
            nome: nomeDoArquivo,
            tamanhoBytes: tamanhoBytes,
            hash: hashDoArquivo,
            atorUsuarioId: atorUsuarioId,
            totalLinhas: resultadoDaLeitura.Linhas.Count,
            candidatosCriados: candidatosCriados,
            duplicados: duplicados,
            comPendenciaDeTipo: comPendencia,
            avisos: avisos,
            agora: agora);
        ((IEntidadeDaOrganizacao)lote).OrganizacaoId = organizacaoId;
        _dbContext.LotesImportacao.Add(lote);

        // Segunda passagem: cria os candidatos.
        foreach (var (linha, pendenciaDeTipo) in aCriar)
        {
            var nomeNormalizado = Normalizar(linha.Nome ?? string.Empty);
            var endereco = MontarEndereco(linha);
            var enderecoNormalizado = Normalizar(endereco ?? string.Empty);

            var candidato = PontoImportado.Criar(
                loteImportacaoId: lote.Id,
                fonte: fonte,
                identificadorNaFonte: linha.IdentificadorNaOrigem,
                nome: linha.Nome ?? string.Empty,
                endereco: endereco,
                latitude: linha.Latitude ?? 0,
                longitude: linha.Longitude ?? 0,
                tiposLidos: linha.Tipos.Count > 0 ? string.Join(";", linha.Tipos) : null,
                horariosLidos: null,
                pendenciaDeTipo: pendenciaDeTipo,
                nomeNormalizado: nomeNormalizado,
                enderecoNormalizado: string.IsNullOrWhiteSpace(enderecoNormalizado) ? null : enderecoNormalizado,
                duplicadoDeId: null,
                agora: agora);
            ((IEntidadeDaOrganizacao)candidato).OrganizacaoId = organizacaoId;

            _dbContext.PontosImportados.Add(candidato);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ResultadoDoLote(
            LoteImportacaoId: lote.Id,
            TotalLinhas: resultadoDaLeitura.Linhas.Count,
            CandidatosCriados: candidatosCriados,
            Duplicados: duplicados,
            ComPendenciaDeTipo: comPendencia,
            LoteJaExistente: false);
    }

    private static TipoResiduo? ResolverTipo(IReadOnlyList<TipoResiduo> habilitados, string texto)
    {
        var normalizado = texto.Trim();
        return habilitados.FirstOrDefault(t =>
            string.Equals(t.Codigo, normalizado, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(t.Nome, normalizado, StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalizar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var lower = valor.Trim().ToLowerInvariant();
        var sb = new StringBuilder(lower.Length);
        foreach (var c in lower)
        {
            sb.Append(c switch
            {
                'á' or 'à' or 'ã' or 'â' => 'a',
                'é' or 'ê' => 'e',
                'í' => 'i',
                'ó' or 'ô' or 'õ' => 'o',
                'ú' => 'u',
                'ç' => 'c',
                _ => c,
            });
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string? MontarEndereco(LinhaDeImportacao linha)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(linha.Rua)) partes.Add(linha.Rua.Trim());
        if (!string.IsNullOrWhiteSpace(linha.Numero)) partes.Add(linha.Numero.Trim());
        if (!string.IsNullOrWhiteSpace(linha.Bairro)) partes.Add(linha.Bairro.Trim());
        if (!string.IsNullOrWhiteSpace(linha.Municipio)) partes.Add(linha.Municipio.Trim());
        if (!string.IsNullOrWhiteSpace(linha.Uf)) partes.Add(linha.Uf.Trim());
        if (!string.IsNullOrWhiteSpace(linha.Cep)) partes.Add($"CEP {linha.Cep.Trim()}");
        return partes.Count == 0 ? null : string.Join(", ", partes);
    }

    private static double DistanciaMetros(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        var dLat = (lat2 - lat1) * Math.PI / 180;
        var dLon = (lon2 - lon1) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }
}

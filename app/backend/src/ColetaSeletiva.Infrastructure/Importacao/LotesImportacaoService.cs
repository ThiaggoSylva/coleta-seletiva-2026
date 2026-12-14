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

        var pontosExistentes = await _dbContext.PontosDeColeta
            .AsNoTracking()
            .Where(p => p.OrganizacaoId == organizacaoId && p.ExcluidoEmUtc == null)
            .Select(p => new { p.Id, p.Nome, p.Rua, p.Localizacao })
            .ToListAsync(cancellationToken);

        var municipios = (await _dbContext.Municipios
                .AsNoTracking()
                .Select(m => new { m.Id, m.Nome, m.Uf })
                .ToListAsync(cancellationToken))
            .Select(m => (m.Id, m.Nome, m.Uf))
            .ToList();

        // Primeira passagem: classifica cada linha e monta a lista de candidatos a criar.
        var aCriar = new List<(LinhaDeImportacao Linha, bool PendenciaDeTipo, Guid? DuplicadoDeId, int? IndiceDuplicadoNovo)>();
        var duplicados = 0;

        foreach (var linha in resultadoDaLeitura.Linhas)
        {
            if (linha.Erros.Count > 0)
            {
                continue;
            }

            var nomeNormalizado = NormalizacaoDeCandidato.Normalizar(linha.Nome ?? string.Empty);
            var endereco = MontarEndereco(linha);
            var enderecoNormalizado = NormalizacaoDeCandidato.Normalizar(endereco ?? string.Empty);

            var lat = linha.Latitude ?? 0;
            var lon = linha.Longitude ?? 0;

            Guid? duplicadoDeId = null;
            int? indiceDuplicadoNovo = null;
            double? menorDistancia = null;

            // Candidatos pendentes existentes.
            foreach (var c in candidatosExistentes.Where(c => c.Situacao == SituacaoCandidato.Pendente))
            {
                var cNome = NormalizacaoDeCandidato.Normalizar(c.Nome);
                var cEndereco = NormalizacaoDeCandidato.Normalizar(c.Endereco);
                var nomeIgual = !string.IsNullOrWhiteSpace(nomeNormalizado)
                    && string.Equals(cNome, nomeNormalizado, StringComparison.Ordinal);
                var enderecoIgual = !string.IsNullOrWhiteSpace(enderecoNormalizado)
                    && string.Equals(cEndereco, enderecoNormalizado, StringComparison.Ordinal);

                if (!nomeIgual && !enderecoIgual)
                {
                    continue;
                }

                if (string.IsNullOrWhiteSpace(linha.IdentificadorNaOrigem) || c.IdentificadorNaFonte != linha.IdentificadorNaOrigem || c.Fonte != fonte)
                {
                    // identificador diferente: ainda pode ser duplicata por proximidade+nome/endereço
                }

                var dist = DistanciaMetros(c.Latitude, c.Longitude, lat, lon);
                if (dist > ParametrosDeDeduplicacao.RaioTotalMetros)
                {
                    continue;
                }

                if (menorDistancia is null || dist < menorDistancia.Value)
                {
                    menorDistancia = dist;
                    duplicadoDeId = c.Id;
                    indiceDuplicadoNovo = null;
                }
            }

            // Pontos existentes da organização.
            foreach (var p in pontosExistentes)
            {
                var pLat = p.Localizacao.Y;
                var pLon = p.Localizacao.X;
                var pNome = NormalizacaoDeCandidato.Normalizar(p.Nome);
                var pEndereco = NormalizacaoDeCandidato.Normalizar(p.Rua);
                var nomeIgual = !string.IsNullOrWhiteSpace(nomeNormalizado)
                    && string.Equals(pNome, nomeNormalizado, StringComparison.Ordinal);
                var enderecoIgual = !string.IsNullOrWhiteSpace(enderecoNormalizado)
                    && string.Equals(pEndereco, enderecoNormalizado, StringComparison.Ordinal);

                if (!nomeIgual && !enderecoIgual)
                {
                    continue;
                }

                var dist = DistanciaMetros(pLat, pLon, lat, lon);
                if (dist > ParametrosDeDeduplicacao.RaioTotalMetros)
                {
                    continue;
                }

                if (menorDistancia is null || dist < menorDistancia.Value)
                {
                    menorDistancia = dist;
                    duplicadoDeId = p.Id;
                    indiceDuplicadoNovo = null;
                }
            }

            // Candidatos aceitos no mesmo lote, antes da gravação.
            for (var indice = 0; indice < aCriar.Count; indice++)
            {
                var anterior = aCriar[indice].Linha;
                var aNome = NormalizacaoDeCandidato.Normalizar(anterior.Nome ?? string.Empty);
                var aEndereco = NormalizacaoDeCandidato.Normalizar(MontarEndereco(anterior) ?? string.Empty);
                var mesmoNome = !string.IsNullOrWhiteSpace(nomeNormalizado)
                    && string.Equals(aNome, nomeNormalizado, StringComparison.Ordinal);
                var mesmoEndereco = !string.IsNullOrWhiteSpace(enderecoNormalizado)
                    && string.Equals(aEndereco, enderecoNormalizado, StringComparison.Ordinal);
                if (!mesmoNome && !mesmoEndereco)
                {
                    continue;
                }

                var dist = DistanciaMetros(
                    anterior.Latitude ?? 0,
                    anterior.Longitude ?? 0,
                    lat,
                    lon);
                if (dist > ParametrosDeDeduplicacao.RaioTotalMetros)
                {
                    continue;
                }

                if (menorDistancia is null || dist < menorDistancia.Value)
                {
                    menorDistancia = dist;
                    duplicadoDeId = null;
                    indiceDuplicadoNovo = indice;
                }
            }

            // Idempotência por origem/identificador: se mesmo identificador+fonte já existe, reutiliza (não duplica).
            var existenteMesmaOrigem = candidatosExistentes.FirstOrDefault(c =>
                !string.IsNullOrWhiteSpace(linha.IdentificadorNaOrigem)
                && c.IdentificadorNaFonte == linha.IdentificadorNaOrigem
                && c.Fonte == fonte);

            if (existenteMesmaOrigem is not null)
            {
                duplicados++;
                continue;
            }

            if (duplicadoDeId is not null || indiceDuplicadoNovo is not null)
            {
                duplicados++;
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

            aCriar.Add((linha, pendenciaDeTipo, duplicadoDeId, indiceDuplicadoNovo));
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
        var idsCriados = new List<Guid>(aCriar.Count);
        foreach (var (linha, pendenciaDeTipo, duplicadoDeId, indiceDuplicadoNovo) in aCriar)
        {
            var nomeNormalizado = NormalizacaoDeCandidato.Normalizar(linha.Nome ?? string.Empty);
            var endereco = MontarEndereco(linha);
            var enderecoNormalizado = NormalizacaoDeCandidato.Normalizar(endereco ?? string.Empty);

            var municipioId = ResolverMunicipio(municipios, linha);

            var candidato = PontoImportado.Criar(
                loteImportacaoId: lote.Id,
                fonte: fonte,
                identificadorNaFonte: linha.IdentificadorNaOrigem,
                nome: linha.Nome ?? string.Empty,
                endereco: endereco,
                latitude: linha.Latitude ?? 0,
                longitude: linha.Longitude ?? 0,
                tiposLidos: linha.Tipos.Count > 0 ? string.Join(";", linha.Tipos) : null,
                horariosLidos: linha.HorariosLidos,
                municipioId: municipioId,
                atribuicao: linha.Atribuicao,
                pendenciaDeTipo: pendenciaDeTipo,
                nomeNormalizado: nomeNormalizado,
                enderecoNormalizado: string.IsNullOrWhiteSpace(enderecoNormalizado) ? null : enderecoNormalizado,
                duplicadoDeId: duplicadoDeId,
                agora: agora);
            ((IEntidadeDaOrganizacao)candidato).OrganizacaoId = organizacaoId;

            if (indiceDuplicadoNovo is int indice)
            {
                candidato.MarcarDuplicado(idsCriados[indice]);
            }

            _dbContext.PontosImportados.Add(candidato);
            idsCriados.Add(candidato.Id);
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

    public async Task<LoteImportacaoResposta?> ObterAsync(
        Guid organizacaoId,
        Guid loteId,
        CancellationToken cancellationToken = default)
    {
        var lote = await _dbContext.LotesImportacao
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == loteId && item.OrganizacaoId == organizacaoId,
                cancellationToken);

        return lote is null
            ? null
            : new LoteImportacaoResposta(
                lote.Id,
                lote.Fonte.ToString(),
                lote.Nome,
                lote.TamanhoBytes,
                lote.CriadoEmUtc,
                lote.TotalLinhas,
                lote.CandidatosCriados,
                lote.Duplicados,
                lote.ComPendenciaDeTipo,
                lote.Avisos,
                LoteJaExistente: false);
    }

    public async Task<PaginaDeCandidatos?> ListarCandidatosAsync(
        Guid organizacaoId,
        Guid loteId,
        SituacaoCandidato? situacao,
        int? municipioId,
        int pagina,
        int tamanho,
        CancellationToken cancellationToken = default)
    {
        var loteExiste = await _dbContext.LotesImportacao
            .AsNoTracking()
            .AnyAsync(
                lote => lote.Id == loteId && lote.OrganizacaoId == organizacaoId,
                cancellationToken);

        if (!loteExiste)
        {
            return null;
        }

        var consulta = _dbContext.PontosImportados
            .AsNoTracking()
            .Where(candidato =>
                candidato.OrganizacaoId == organizacaoId
                && candidato.LoteImportacaoId == loteId);

        if (situacao is not null)
        {
            consulta = consulta.Where(candidato => candidato.Situacao == situacao);
        }

        if (municipioId is int municipioFiltro)
        {
            consulta = consulta.Where(candidato => candidato.MunicipioId == municipioFiltro);
        }

        var total = await consulta.CountAsync(cancellationToken);
        var itens = await consulta
            .OrderBy(candidato => candidato.CriadoEmUtc)
            .ThenBy(candidato => candidato.Id)
            .Skip((pagina - 1) * tamanho)
            .Take(tamanho)
            .Select(candidato => new CandidatoDeImportacaoResposta(
                candidato.Id,
                candidato.LoteImportacaoId,
                candidato.Nome,
                candidato.Endereco,
                candidato.Latitude,
                candidato.Longitude,
                candidato.TiposLidos,
                candidato.HorariosLidos,
                candidato.MunicipioId,
                candidato.PendenciaDeTipo,
                candidato.Situacao.ToString(),
                candidato.DuplicadoDeId,
                candidato.PontoDeColetaId))
            .ToListAsync(cancellationToken);

        return new PaginaDeCandidatos(itens, total, pagina, tamanho);
    }

    private static int? ResolverMunicipio(
        IReadOnlyList<(int Id, string Nome, string Uf)> municipios,
        LinhaDeImportacao linha)
    {
        if (string.IsNullOrWhiteSpace(linha.Municipio))
        {
            return null;
        }

        var nome = NormalizacaoDeCandidato.Normalizar(linha.Municipio);
        var uf = linha.Uf?.Trim();

        var correspondencia = municipios.FirstOrDefault(municipio =>
            NormalizacaoDeCandidato.Normalizar(municipio.Nome) == nome
            && (string.IsNullOrWhiteSpace(uf)
                || string.Equals(municipio.Uf, uf, StringComparison.OrdinalIgnoreCase)));

        return correspondencia.Id == 0 ? null : correspondencia.Id;
    }

    private static TipoResiduo? ResolverTipo(IReadOnlyList<TipoResiduo> habilitados, string texto)
    {
        var normalizado = texto.Trim();
        return habilitados.FirstOrDefault(t =>
            string.Equals(t.Codigo, normalizado, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(t.Nome, normalizado, StringComparison.OrdinalIgnoreCase));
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

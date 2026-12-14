using System.Security.Cryptography;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Domain.Entidades;
using FluentResults;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>Relatório público de um lote de importação (RF-28; DT-43).</summary>
public sealed record LoteImportacaoResposta(
    Guid Id,
    string Fonte,
    string Nome,
    long TamanhoBytes,
    DateTimeOffset CriadoEmUtc,
    int TotalLinhas,
    int CandidatosCriados,
    int Duplicados,
    int ComPendenciaDeTipo,
    string? Avisos,
    bool LoteJaExistente);

/// <summary>Candidato da fila de curadoria, sem dados pessoais (RNF-13).</summary>
public sealed record CandidatoDeImportacaoResposta(
    Guid Id,
    Guid LoteImportacaoId,
    string Nome,
    string? Endereco,
    double Latitude,
    double Longitude,
    string? TiposLidos,
    string? HorariosLidos,
    int? MunicipioId,
    bool PendenciaDeTipo,
    string Situacao,
    Guid? DuplicadoDeId,
    Guid? PontoDeColetaId);

public sealed record PaginaDeCandidatos(
    IReadOnlyList<CandidatoDeImportacaoResposta> Itens,
    int Total,
    int Pagina,
    int Tamanho);

/// <summary>
/// Recebe o upload de planilha, valida limites e delega a leitura e a persistência
/// do lote (RF-28; RNF-12; DT-43).
/// </summary>
public sealed class ImportarLoteHandler
{
    private const int TamanhoMaximoEmBytes = LimitesDaImportacao.TamanhoMaximoDeArquivoEmBytes;
    private const int LinhasMaximas = LimitesDaImportacao.NumeroMaximoDeLinhas;

    private readonly ITenantContext _tenantContext;
    private readonly IImportadorDePontos _importador;
    private readonly ILotesImportacao _lotes;
    private readonly TimeProvider _relogio;

    public ImportarLoteHandler(
        ITenantContext tenantContext,
        IImportadorDePontos importador,
        ILotesImportacao lotes,
        TimeProvider relogio)
    {
        _tenantContext = tenantContext;
        _importador = importador;
        _lotes = lotes;
        _relogio = relogio;
    }

    public async Task<Result<LoteImportacaoResposta>> ExecutarAsync(
        Stream conteudo,
        string nomeDoArquivo,
        long tamanhoBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<LoteImportacaoResposta>(escopo.Errors);
        }

        if (string.IsNullOrWhiteSpace(nomeDoArquivo))
        {
            return Result.Fail<LoteImportacaoResposta>(
                new ErroDeValidacao("arquivo", "O arquivo é obrigatório."));
        }

        if (tamanhoBytes <= 0)
        {
            return Result.Fail<LoteImportacaoResposta>(
                new ErroDeValidacao("arquivo", "O arquivo está vazio."));
        }

        if (tamanhoBytes > TamanhoMaximoEmBytes)
        {
            return Result.Fail<LoteImportacaoResposta>(
                new ErroDeArquivoGrande(
                    $"O arquivo excede o limite de {TamanhoMaximoEmBytes} bytes."));
        }

        using var buffer = new MemoryStream();
        var limite = TamanhoMaximoEmBytes + 1;
        var copiados = 0;
        var bloco = new byte[81920];
        int lidos;
        while ((lidos = await conteudo.ReadAsync(bloco, cancellationToken)) > 0)
        {
            copiados += lidos;
            if (copiados > limite)
            {
                return Result.Fail<LoteImportacaoResposta>(
                    new ErroDeArquivoGrande(
                        $"O arquivo excede o limite de {TamanhoMaximoEmBytes} bytes."));
            }

            await buffer.WriteAsync(bloco.AsMemory(0, lidos), cancellationToken);
        }

        buffer.Position = 0;
        var hash = Convert.ToHexStringLower(SHA256.HashData(buffer.ToArray()));
        buffer.Position = 0;

        var leitura = await _importador.ImportarAsync(buffer, nomeDoArquivo, cancellationToken);
        if (leitura.ErrosDoArquivo.Count > 0)
        {
            var mensagem = leitura.ErrosDoArquivo[0];
            if (mensagem.Contains("excede o limite", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail<LoteImportacaoResposta>(new ErroDeArquivoGrande(mensagem));
            }

            if (mensagem.Contains("Extensão", StringComparison.OrdinalIgnoreCase)
                || mensagem.Contains("Cabeçalho", StringComparison.OrdinalIgnoreCase)
                || mensagem.Contains("vazio", StringComparison.OrdinalIgnoreCase))
            {
                return Result.Fail<LoteImportacaoResposta>(
                    new ErroDeValidacao("arquivo", mensagem));
            }

            return Result.Fail<LoteImportacaoResposta>(new ErroDeArquivoRecusado(mensagem));
        }

        var linhas = leitura.Linhas.Where(linha => linha.Erros.Count == 0).ToList();
        if (linhas.Count > LinhasMaximas)
        {
            return Result.Fail<LoteImportacaoResposta>(
                new ErroDeArquivoGrande(
                    $"Número de linhas excede o limite de {LinhasMaximas}."));
        }

        var resultado = await _lotes.ImportarAsync(
            escopo.Value.OrganizacaoId,
            escopo.Value.AtorUsuarioId,
            FonteImportacao.Planilha,
            nomeDoArquivo,
            tamanhoBytes,
            hash,
            leitura with { Linhas = linhas },
            avisos: leitura.Linhas.Count != linhas.Count
                ? $"{leitura.Linhas.Count - linhas.Count} linha(s) inválida(s) descartada(s)."
                : null,
            cancellationToken);

        return Result.Ok(new LoteImportacaoResposta(
            resultado.LoteImportacaoId,
            FonteImportacao.Planilha.ToString(),
            nomeDoArquivo,
            tamanhoBytes,
            _relogio.GetUtcNow(),
            resultado.TotalLinhas,
            resultado.CandidatosCriados,
            resultado.Duplicados,
            resultado.ComPendenciaDeTipo,
            null,
            resultado.LoteJaExistente));
    }
}

public sealed class ObterLoteDeImportacaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly ILotesImportacao _lotes;

    public ObterLoteDeImportacaoHandler(ITenantContext tenantContext, ILotesImportacao lotes)
    {
        _tenantContext = tenantContext;
        _lotes = lotes;
    }

    public async Task<Result<LoteImportacaoResposta>> ExecutarAsync(
        Guid loteId,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<LoteImportacaoResposta>(escopo.Errors);
        }

        var lote = await _lotes.ObterAsync(escopo.Value.OrganizacaoId, loteId, cancellationToken);
        if (lote is null)
        {
            return Result.Fail<LoteImportacaoResposta>(
                new ErroNaoEncontrado("Lote de importação não encontrado."));
        }

        return Result.Ok(lote);
    }
}

public sealed class ListarCandidatosDeImportacaoHandler
{
    private const int TamanhoMaximoDaPagina = 100;

    private readonly ITenantContext _tenantContext;
    private readonly ILotesImportacao _lotes;

    public ListarCandidatosDeImportacaoHandler(ITenantContext tenantContext, ILotesImportacao lotes)
    {
        _tenantContext = tenantContext;
        _lotes = lotes;
    }

    public async Task<Result<PaginaDeCandidatos>> ExecutarAsync(
        Guid loteId,
        string? situacao,
        int? municipioId,
        int pagina,
        int tamanho,
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<PaginaDeCandidatos>(escopo.Errors);
        }

        pagina = pagina < 1 ? 1 : pagina;
        tamanho = tamanho is < 1 or > TamanhoMaximoDaPagina ? 20 : tamanho;

        if (municipioId is <= 0)
        {
            return Result.Fail<PaginaDeCandidatos>(
                new ErroDeValidacao("municipioId", "Informe um município válido."));
        }

        SituacaoCandidato? filtro = null;
        if (!string.IsNullOrWhiteSpace(situacao))
        {
            if (!Enum.TryParse<SituacaoCandidato>(situacao, ignoreCase: true, out var valor))
            {
                return Result.Fail<PaginaDeCandidatos>(
                    new ErroDeValidacao("situacao", "Situação inválida. Use Pendente, Aprovada ou Rejeitada."));
            }

            filtro = valor;
        }

        var paginaDeCandidatos = await _lotes.ListarCandidatosAsync(
            escopo.Value.OrganizacaoId,
            loteId,
            filtro,
            municipioId,
            pagina,
            tamanho,
            cancellationToken);

        if (paginaDeCandidatos is null)
        {
            return Result.Fail<PaginaDeCandidatos>(
                new ErroNaoEncontrado("Lote de importação não encontrado."));
        }

        return Result.Ok(paginaDeCandidatos);
    }
}

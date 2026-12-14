using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>Limites padrão da importação de planilha (RNF-12).</summary>
public static class LimitesDaImportacao
{
    public const int TamanhoMaximoDeArquivoEmBytes = 5 * 1024 * 1024;
    public const int NumeroMaximoDeLinhas = 5000;
    public const string ExtensaoCsv = ".csv";
    public const string ExtensaoXlsx = ".xlsx";
}

/// <summary>Linha lida de uma planilha, antes da persistência (RNF-12, RNF-13).</summary>
public sealed record LinhaDeImportacao(
    int NumeroDaLinha,
    string? Nome,
    string? Municipio,
    string? Uf,
    string? Bairro,
    string? Rua,
    string? Numero,
    string? Complemento,
    string? Cep,
    double? Latitude,
    double? Longitude,
    string? Observacoes,
    IReadOnlyList<string> Tipos,
    string? IdentificadorNaOrigem,
    string? HorariosLidos,
    string? Atribuicao,
    IReadOnlyList<string> Erros);

/// <summary>Resultado da leitura de uma planilha.</summary>
public sealed record ResultadoDaImportacao(
    IReadOnlyList<LinhaDeImportacao> Linhas,
    IReadOnlyList<string> ErrosDoArquivo);

/// <summary>
/// Porta de leitura de planilhas (CSV/XLSX) para a fila de curadoria (RF-28, RNF-12, RNF-13).
/// A implementação valida extensão, assinatura, codificação e cabeçalho antes de ler as linhas,
/// aplica limites configuráveis e nunca avalia fórmulas nem executa conteúdo.
/// </summary>
public interface IImportadorDePontos
{
    Task<ResultadoDaImportacao> ImportarAsync(
        Stream conteudo,
        string nomeDoArquivo,
        CancellationToken cancellationToken = default);
}

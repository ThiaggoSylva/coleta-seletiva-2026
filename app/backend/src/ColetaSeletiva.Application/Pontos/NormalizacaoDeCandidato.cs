using System.Text;

namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Parâmetros determinísticos da deduplicação (DT-44).
/// </summary>
public static class ParametrosDeDeduplicacao
{
    public const double RaioMetros = 50;
    public const double ToleranciaMetros = 0.5;
    public const double RaioTotalMetros = RaioMetros + ToleranciaMetros;
}

/// <summary>
/// Normalização de texto usada na detecção de duplicatas (DT-44).
/// </summary>
public static class NormalizacaoDeCandidato
{
    public static string Normalizar(string? valor)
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
}
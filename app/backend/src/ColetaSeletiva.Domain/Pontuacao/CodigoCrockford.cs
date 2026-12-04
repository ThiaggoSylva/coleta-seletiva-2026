using System.Security.Cryptography;

namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>
/// Código pessoal opaco do cidadão em Crockford Base32 com dígito verificador
/// (RF-06; DT-34). Não contém dado pessoal e nunca é usado como autenticação.
/// </summary>
public static class CodigoCrockford
{
    /// <summary>Alfabeto Crockford: sem I, L, O e U para evitar ambiguidade.</summary>
    public const string Alfabeto = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    /// <summary>
    /// Alfabeto de verificação: os 32 símbolos do corpo mais quatro sinais. O `U`
    /// fica fora porque a normalização da leitura o converte em `V`.
    /// </summary>
    public const string AlfabetoDeVerificacao = "0123456789ABCDEFGHJKMNPQRSTVWXYZ*~$=";

    public const int TamanhoDoCorpo = 10;
    public const int TamanhoTotal = TamanhoDoCorpo + 1;

    /// <summary>Gera um código novo: 10 símbolos aleatórios e o dígito verificador.</summary>
    public static string Gerar()
    {
        Span<char> corpo = stackalloc char[TamanhoDoCorpo];
        for (var indice = 0; indice < TamanhoDoCorpo; indice++)
        {
            corpo[indice] = Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)];
        }

        return string.Concat(new string(corpo), DigitoVerificador(corpo).ToString());
    }

    /// <summary>
    /// Normaliza a leitura digitada: remove separadores, converte para maiúsculas e
    /// aplica as substituições Crockford (I e L → 1; O → 0; U → V).
    /// </summary>
    public static string Normalizar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        Span<char> normalizado = stackalloc char[valor.Length];
        var tamanho = 0;
        foreach (var caractere in valor)
        {
            if (caractere is '-' or ' ')
            {
                continue;
            }

            var maiusculo = char.ToUpperInvariant(caractere);
            maiusculo = maiusculo switch
            {
                'I' or 'L' => '1',
                'O' => '0',
                'U' => 'V',
                _ => maiusculo,
            };

            normalizado[tamanho++] = maiusculo;
        }

        return new string(normalizado[..tamanho]);
    }

    /// <summary>Indica se o valor, já normalizado, é um código íntegro.</summary>
    public static bool EhValido(string? valor)
    {
        var normalizado = Normalizar(valor);
        if (normalizado.Length != TamanhoTotal)
        {
            return false;
        }

        var corpo = normalizado[..TamanhoDoCorpo];
        foreach (var caractere in corpo)
        {
            if (!Alfabeto.Contains(caractere, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return DigitoVerificador(corpo) == normalizado[TamanhoDoCorpo];
    }

    private static char DigitoVerificador(ReadOnlySpan<char> corpo)
    {
        var resto = 0;
        foreach (var caractere in corpo)
        {
            var valor = Alfabeto.IndexOf(caractere, StringComparison.Ordinal);
            if (valor < 0)
            {
                throw new ArgumentException("O corpo do código contém símbolo inválido.", nameof(corpo));
            }

            resto = (resto * Alfabeto.Length + valor) % AlfabetoDeVerificacao.Length;
        }

        return AlfabetoDeVerificacao[resto];
    }
}

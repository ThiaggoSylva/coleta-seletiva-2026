using System.Security.Cryptography;
using System.Text;

namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Geração e verificação do código pessoal do cidadão em Crockford Base32 (RF-06; DT-47).
/// São oito símbolos aleatórios mais um dígito verificador por módulo 37, sem dado pessoal.
/// O código não é credencial de autenticação.
/// </summary>
public static class GeradorDeCodigoDoCidadao
{
    public const int QuantidadeDeSimbolos = 8;

    public const int Tamanho = QuantidadeDeSimbolos + 1;

    private const string Alfabeto = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

    // O padrão Crockford usa cinco símbolos adicionais no dígito verificador.
    private const string AlfabetoComVerificador = Alfabeto + "*~$=U";

    public static string Gerar()
    {
        var codigo = new StringBuilder(Tamanho);

        for (var indice = 0; indice < QuantidadeDeSimbolos; indice++)
        {
            codigo.Append(Alfabeto[RandomNumberGenerator.GetInt32(Alfabeto.Length)]);
        }

        var simbolos = codigo.ToString();
        codigo.Append(CalcularDigitoVerificador(simbolos));

        return codigo.ToString();
    }

    /// <summary>
    /// Padroniza o código digitado: sem espaços e hífens, em maiúsculas, com as confusões
    /// do alfabeto Crockford resolvidas (<c>I</c> e <c>L</c> viram <c>1</c>; <c>O</c> vira <c>0</c>).
    /// </summary>
    public static string Normalizar(string codigo)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codigo);

        var normalizado = new StringBuilder(codigo.Length);

        foreach (var caractere in codigo.Trim().ToUpperInvariant())
        {
            if (caractere is '-' or ' ')
            {
                continue;
            }

            normalizado.Append(caractere switch
            {
                'I' or 'L' => '1',
                'O' => '0',
                _ => caractere,
            });
        }

        return normalizado.ToString();
    }

    /// <summary>Valida o tamanho, o alfabeto e o dígito verificador do código.</summary>
    public static bool Verificar(string codigo)
    {
        if (string.IsNullOrWhiteSpace(codigo))
        {
            return false;
        }

        var normalizado = Normalizar(codigo);
        if (normalizado.Length != Tamanho)
        {
            return false;
        }

        var simbolos = normalizado[..QuantidadeDeSimbolos];
        var verificador = normalizado[^1];

        if (!simbolos.All(caractere => Alfabeto.Contains(caractere))
            || !AlfabetoComVerificador.Contains(verificador))
        {
            return false;
        }

        return CalcularDigitoVerificador(simbolos) == verificador;
    }

    private static char CalcularDigitoVerificador(string simbolos)
    {
        long valor = 0;

        foreach (var caractere in simbolos)
        {
            var posicao = Alfabeto.IndexOf(caractere);
            if (posicao < 0)
            {
                throw new ArgumentException(
                    "O código contém símbolo fora do alfabeto Crockford.",
                    nameof(simbolos));
            }

            valor = (valor * Alfabeto.Length) + posicao;
        }

        return AlfabetoComVerificador[(int)(valor % AlfabetoComVerificador.Length)];
    }
}

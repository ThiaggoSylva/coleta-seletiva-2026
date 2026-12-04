namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>
/// Cálculo de pontos de reconhecimento (RN-01, RN-02; DT-25). Funções puras para
/// que o piso e a correção sejam verificáveis sem banco nem relógio.
/// </summary>
public static class PoliticaDePontos
{
    /// <summary>
    /// Pontos de um registro: <c>piso(quantidade × fator)</c>, em inteiros (RN-01).
    /// Retorna zero quando o produto não alcança um ponto inteiro.
    /// </summary>
    public static int Calcular(decimal quantidade, decimal fator)
    {
        if (quantidade <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                quantidade,
                "A quantidade deve ser positiva.");
        }

        if (fator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fator), fator, "O fator deve ser positivo.");
        }

        var pontos = decimal.Floor(quantidade * fator);
        return pontos <= 0 ? 0 : (int)pontos;
    }

    /// <summary>
    /// Diferença a lançar como correção: pontos recalculados menos os já creditados
    /// para o registro (RN-02).
    /// </summary>
    public static int DiferencaDeCorrecao(int pontosJaCreditados, decimal totalAtual, decimal fator)
    {
        if (pontosJaCreditados < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosJaCreditados),
                pontosJaCreditados,
                "Os pontos já creditados não podem ser negativos.");
        }

        if (fator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fator), fator, "O fator deve ser positivo.");
        }

        if (totalAtual < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(totalAtual),
                totalAtual,
                "O total do registro não pode ser negativo.");
        }

        var recalculado = Calcular(totalAtual > 0 ? totalAtual : 0m, fator);
        return recalculado - pontosJaCreditados;
    }

    /// <summary>
    /// Divide a diferença de correção entre o desconto permitido pelo saldo e o
    /// excedente que vira pendência, sem deixar o saldo negativo (RN-02).
    /// </summary>
    public static (int Desconto, int Excedente) LimitarAoSaldo(int diferenca, int saldoAtual)
    {
        if (saldoAtual < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(saldoAtual),
                saldoAtual,
                "O saldo atual não pode ser negativo.");
        }

        if (diferenca >= 0)
        {
            return (diferenca, 0);
        }

        var desconto = Math.Max(diferenca, -saldoAtual);
        return (desconto, diferenca - desconto);
    }
}

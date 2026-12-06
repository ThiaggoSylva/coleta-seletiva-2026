namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Resultado de uma correção de ajuste (RF-08; RN-02; DT-45).
/// A pendência é sempre positiva e não entra no saldo nem no nível.
/// </summary>
public readonly record struct CorrecaoDePontos(int PontosDaCorrecao, int PontosDaPendencia);

/// <summary>
/// Cálculo de pontos de um registro de volume (RF-05; RN-01; DT-45).
/// Pontos = piso(total do registro x fator vigente na data local), em inteiros.
/// </summary>
public static class CalculoDePontos
{
    public static int Calcular(decimal quantidade, decimal fator)
    {
        if (quantidade < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                quantidade,
                "A quantidade não pode ser negativa no cálculo de pontos.");
        }

        if (fator < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fator),
                fator,
                "O fator de pontos não pode ser negativo.");
        }

        var bruto = Math.Floor(quantidade * fator);
        if (bruto <= 0)
        {
            return 0;
        }

        if (bruto > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantidade),
                quantidade,
                "O resultado do cálculo de pontos excede o limite permitido.");
        }

        return (int)bruto;
    }

    /// <summary>
    /// Calcula o lançamento compensatório de um ajuste de volume (RF-08; RN-02; DT-45):
    /// a diferença entre os pontos recalculados e os já creditados. Quando a diferença
    /// negativa supera o saldo disponível, o saldo é limitado a zero e o excedente vira
    /// pendência, que não entra no saldo nem no nível.
    /// </summary>
    public static CorrecaoDePontos CalcularCorrecao(
        int pontosRecalculados,
        int pontosJaCreditados,
        long saldoDisponivel)
    {
        if (pontosRecalculados < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosRecalculados),
                pontosRecalculados,
                "Os pontos recalculados não podem ser negativos.");
        }

        var diferenca = (long)pontosRecalculados - pontosJaCreditados;
        if (diferenca >= 0)
        {
            if (diferenca > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pontosJaCreditados),
                    pontosJaCreditados,
                    "A diferença da correção excede o limite permitido.");
            }

            return new CorrecaoDePontos((int)diferenca, 0);
        }

        var excedente = -diferenca;
        if (excedente > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosJaCreditados),
                pontosJaCreditados,
                "O excedente da correção excede o limite permitido.");
        }

        var limite = (int)Math.Min(Math.Max(saldoDisponivel, 0), excedente);
        return new CorrecaoDePontos(-limite, (int)excedente - limite);
    }
}

namespace ColetaSeletiva.Domain.Pontos;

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
}

namespace ColetaSeletiva.Domain.Retiradas;

/// <summary>
/// Ponto candidato à ordenação da rota; coordenadas são opcionais porque a
/// retirada pode não ter localização conhecida (RF-12; RN-05).
/// </summary>
public readonly record struct PontoDaRota(Guid Id, double? Latitude, double? Longitude);

/// <summary>
/// Sugestão de ordem por vizinho mais próximo, com desempate determinístico
/// e retiradas sem coordenadas ao final (RF-12; RN-05; CA-07).
/// </summary>
public static class SugestaoDeOrdem
{
    private const double RaioDaTerraEmMetros = 6_371_000d;

    /// <summary>
    /// Devolve os identificadores na ordem sugerida. A sequência parte do
    /// primeiro ponto com coordenadas na ordem de entrada, escolhe sempre o
    /// vizinho mais próximo ainda não visitado, desempata pelo identificador
    /// e posiciona os pontos sem coordenadas ao final, também por identificador.
    /// </summary>
    public static IReadOnlyList<Guid> Sugerir(IReadOnlyCollection<PontoDaRota> pontos)
    {
        ArgumentNullException.ThrowIfNull(pontos);

        if (pontos.Select(ponto => ponto.Id).Distinct().Count() != pontos.Count)
        {
            throw new ArgumentException("Não repita pontos na ordenação.", nameof(pontos));
        }

        foreach (var ponto in pontos)
        {
            if (ponto.Latitude.HasValue != ponto.Longitude.HasValue)
            {
                throw new ArgumentException(
                    "Informe latitude e longitude juntas.",
                    nameof(pontos));
            }

            if (ponto.Latitude is double latitude
                && (latitude < -90 || latitude > 90))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pontos),
                    latitude,
                    "Latitude fora do intervalo válido.");
            }

            if (ponto.Longitude is double longitude
                && (longitude < -180 || longitude > 180))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pontos),
                    longitude,
                    "Longitude fora do intervalo válido.");
            }
        }

        var comLocalizacao = pontos
            .Where(ponto => ponto.Latitude.HasValue)
            .ToList();
        var semLocalizacao = pontos
            .Where(ponto => !ponto.Latitude.HasValue)
            .OrderBy(ponto => ponto.Id)
            .Select(ponto => ponto.Id)
            .ToList();

        if (comLocalizacao.Count == 0)
        {
            return semLocalizacao;
        }

        var resultado = new List<Guid>(pontos.Count);
        var atual = comLocalizacao[0];
        resultado.Add(atual.Id);
        var restantes = comLocalizacao.Skip(1).ToList();

        while (restantes.Count > 0)
        {
            var proximo = restantes
                .OrderBy(ponto => DistanciaEmMetros(atual, ponto))
                .ThenBy(ponto => ponto.Id)
                .First();

            resultado.Add(proximo.Id);
            restantes.Remove(proximo);
            atual = proximo;
        }

        resultado.AddRange(semLocalizacao);

        return resultado;
    }

    /// <summary>Distância Haversine em metros entre dois pontos com coordenadas.</summary>
    public static double DistanciaEmMetros(PontoDaRota origem, PontoDaRota destino)
    {
        if (origem.Latitude is not double latOrigem
            || origem.Longitude is not double lonOrigem
            || destino.Latitude is not double latDestino
            || destino.Longitude is not double lonDestino)
        {
            throw new ArgumentException("Os dois pontos precisam ter coordenadas.");
        }

        var dLat = GrausParaRadianos(latDestino - latOrigem);
        var dLon = GrausParaRadianos(lonDestino - lonOrigem);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
            + Math.Cos(GrausParaRadianos(latOrigem))
            * Math.Cos(GrausParaRadianos(latDestino))
            * Math.Pow(Math.Sin(dLon / 2), 2);

        return 2 * RaioDaTerraEmMetros * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    private static double GrausParaRadianos(double graus) => graus * Math.PI / 180d;
}

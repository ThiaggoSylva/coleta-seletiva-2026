namespace ColetaSeletiva.Application.Pontos;

/// <summary>
/// Faixa de nível vinda da configuração da plataforma (RF-07; DT-46).
/// A ordem no arquivo de configuração define a ordem da faixa, começando em 1.
/// </summary>
public sealed record FaixaDeNivelConfigurada(string Nome, int PontosMinimos);

/// <summary>
/// Faixas globais semeadas por configuração, sem valores fixos no código (RF-07; RN-04; DT-46).
/// </summary>
public sealed record ConfiguracaoDeNiveis(IReadOnlyList<FaixaDeNivelConfigurada> Faixas)
{
    public const int MaximoDeFaixas = 50;

    /// <summary>
    /// Valida a configuração completa antes de gravar qualquer faixa: nomes obrigatórios e
    /// únicos, mínimos não negativos e estritamente crescentes. Configuração inválida impede
    /// a inicialização e nenhuma faixa inconsistente é gravada.
    /// </summary>
    public void Validar()
    {
        if (Faixas is null)
        {
            throw new InvalidOperationException(
                "A configuração 'Pontos:Niveis' não pode ser nula; use uma lista vazia para não semear faixas.");
        }

        if (Faixas.Count > MaximoDeFaixas)
        {
            throw new InvalidOperationException(
                $"A configuração 'Pontos:Niveis' aceita no máximo {MaximoDeFaixas} faixas.");
        }

        var nomes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var minimoAnterior = -1;

        for (var indice = 0; indice < Faixas.Count; indice++)
        {
            var faixa = Faixas[indice];
            var posicao = indice + 1;

            if (string.IsNullOrWhiteSpace(faixa.Nome))
            {
                throw new InvalidOperationException(
                    $"A faixa de nível {posicao} da configuração 'Pontos:Niveis' não tem nome.");
            }

            var nome = faixa.Nome.Trim();
            if (nome.Length > 80)
            {
                throw new InvalidOperationException(
                    $"O nome da faixa de nível {posicao} deve ter no máximo 80 caracteres.");
            }

            if (!nomes.Add(nome))
            {
                throw new InvalidOperationException(
                    $"A faixa de nível '{nome}' está repetida na configuração 'Pontos:Niveis'.");
            }

            if (faixa.PontosMinimos < 0)
            {
                throw new InvalidOperationException(
                    $"Os pontos mínimos da faixa de nível {posicao} não podem ser negativos.");
            }

            if (faixa.PontosMinimos <= minimoAnterior)
            {
                throw new InvalidOperationException(
                    $"Os pontos mínimos da faixa de nível {posicao} devem ser maiores que os da faixa anterior.");
            }

            minimoAnterior = faixa.PontosMinimos;
        }
    }

    /// <summary>Nível de uma faixa válida, sem os pontos mínimos usados só na semeadura.</summary>
    public static NivelDoCidadaoResposta? DerivarNivel(
        IReadOnlyList<FaixaDeNivelDoCidadao> faixas,
        long pontosAcumulados)
    {
        ArgumentNullException.ThrowIfNull(faixas);

        var atual = faixas.LastOrDefault(faixa => faixa.PontosMinimos <= pontosAcumulados);

        return atual is null ? null : new NivelDoCidadaoResposta(atual.Nome, atual.PontosMinimos);
    }

    /// <summary>Próxima faixa acima do acumulado, para exibir quanto falta ao cidadão.</summary>
    public static FaixaDeNivelDoCidadao? DerivarProximaFaixa(
        IReadOnlyList<FaixaDeNivelDoCidadao> faixas,
        long pontosAcumulados)
    {
        ArgumentNullException.ThrowIfNull(faixas);

        return faixas.FirstOrDefault(faixa => faixa.PontosMinimos > pontosAcumulados);
    }
}

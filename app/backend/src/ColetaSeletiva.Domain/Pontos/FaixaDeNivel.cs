namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Faixa global de nível por pontos acumulados (RF-07; RN-04; DT-46).
/// Os valores são semeados por configuração, sem números fixos no código.
/// </summary>
public sealed class FaixaDeNivel
{
    public const int NomeMaxLength = 80;

    private FaixaDeNivel()
    {
    }

    private FaixaDeNivel(Guid id, string nome, int pontosMinimos, int ordem)
    {
        Id = id;
        Nome = nome;
        PontosMinimos = pontosMinimos;
        Ordem = ordem;
    }

    public Guid Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public int PontosMinimos { get; private set; }

    public int Ordem { get; private set; }

    public static FaixaDeNivel Criar(string nome, int pontosMinimos, int ordem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        var nomeNormalizado = nome.Trim();

        if (nomeNormalizado.Length > NomeMaxLength)
        {
            throw new ArgumentException(
                $"O nome da faixa deve ter no máximo {NomeMaxLength} caracteres.",
                nameof(nome));
        }

        if (pontosMinimos < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosMinimos),
                pontosMinimos,
                "Os pontos mínimos não podem ser negativos.");
        }

        if (ordem < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ordem),
                ordem,
                "A ordem da faixa deve ser positiva.");
        }

        return new FaixaDeNivel(Guid.NewGuid(), nomeNormalizado, pontosMinimos, ordem);
    }

    /// <summary>
    /// Reaplica a configuração semeada sem trocar o identificador da faixa (RF-07; DT-46).
    /// </summary>
    public void Atualizar(string nome, int pontosMinimos)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        var nomeNormalizado = nome.Trim();

        if (nomeNormalizado.Length > NomeMaxLength)
        {
            throw new ArgumentException(
                $"O nome da faixa deve ter no máximo {NomeMaxLength} caracteres.",
                nameof(nome));
        }

        if (pontosMinimos < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosMinimos),
                pontosMinimos,
                "Os pontos mínimos não podem ser negativos.");
        }

        Nome = nomeNormalizado;
        PontosMinimos = pontosMinimos;
    }
}

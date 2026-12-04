namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>
/// Faixa global de nível por pontos acumulados (RF-07; RN-04; DT-25). Os valores
/// são definidos pela plataforma; nenhum número fixo é presumido pelo domínio.
/// </summary>
public sealed class FaixaNivel
{
    public const int NomeMaxLength = 60;

    private FaixaNivel()
    {
    }

    private FaixaNivel(Guid id, string nome, int pontosMinimos, int ordem, DateTimeOffset agora)
    {
        Id = id;
        Nome = nome;
        PontosMinimos = pontosMinimos;
        Ordem = ordem;
        CriadoEmUtc = agora.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public int PontosMinimos { get; private set; }

    public int Ordem { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public static FaixaNivel Criar(string nome, int pontosMinimos, int ordem, DateTimeOffset agora)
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

        if (ordem < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(ordem),
                ordem,
                "A ordem da faixa não pode ser negativa.");
        }

        return new FaixaNivel(Guid.NewGuid(), nomeNormalizado, pontosMinimos, ordem, agora);
    }

    public void Atualizar(string nome, int pontosMinimos, int ordem)
    {
        var atualizada = Criar(nome, pontosMinimos, ordem, CriadoEmUtc);
        Nome = atualizada.Nome;
        PontosMinimos = atualizada.PontosMinimos;
        Ordem = atualizada.Ordem;
    }
}

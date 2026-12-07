using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Pontos;

/// <summary>
/// Fator de pontos por tipo habilitado, com vigência (RF-04; RN-01; DT-45).
/// O fator nunca é editado depois de gerar lançamento: é encerrado e substituído.
/// </summary>
public sealed class FatorDePontos : IEntidadeDaOrganizacao
{
    public const decimal FatorMaximo = 999_999_999.999m;

    private FatorDePontos()
    {
    }

    private FatorDePontos(
        Guid id,
        Guid organizacaoId,
        Guid tipoResiduoId,
        decimal fator,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset criadoEmUtc)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        TipoResiduoId = tipoResiduoId;
        Fator = fator;
        VigenteDe = vigenteDe;
        VigenteAte = vigenteAte;
        CriadoEmUtc = criadoEmUtc;
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid TipoResiduoId { get; private set; }

    /// <summary>Pontos por unidade do tipo, com três casas.</summary>
    public decimal Fator { get; private set; }

    public DateOnly VigenteDe { get; private set; }

    public DateOnly? VigenteAte { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(
                nameof(value),
                "A organização do fator de pontos é obrigatória.");
    }

    public static FatorDePontos Criar(
        Guid organizacaoId,
        Guid tipoResiduoId,
        decimal fator,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset criadoEmUtc)
    {
        if (organizacaoId == Guid.Empty)
        {
            throw new ArgumentException("A organização é obrigatória.", nameof(organizacaoId));
        }

        if (tipoResiduoId == Guid.Empty)
        {
            throw new ArgumentException(
                "O tipo de resíduo é obrigatório.",
                nameof(tipoResiduoId));
        }

        if (fator < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fator),
                fator,
                "O fator de pontos não pode ser negativo.");
        }

        if (fator > FatorMaximo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fator),
                fator,
                $"O fator de pontos deve ser menor que {FatorMaximo}.");
        }

        if (decimal.Round(fator, 3) != fator)
        {
            throw new ArgumentException(
                "O fator de pontos aceita no máximo três casas decimais.",
                nameof(fator));
        }

        if (vigenteAte is DateOnly fim && fim < vigenteDe)
        {
            throw new ArgumentException(
                "O fim da vigência não pode ser anterior ao início.",
                nameof(vigenteAte));
        }

        return new FatorDePontos(
            Guid.NewGuid(),
            organizacaoId,
            tipoResiduoId,
            fator,
            vigenteDe,
            vigenteAte,
            criadoEmUtc.ToUniversalTime());
    }

    public bool VigenteEm(DateOnly data) =>
        data >= VigenteDe && (VigenteAte is null || data <= VigenteAte);

    /// <summary>
    /// Encerra a vigência sem alterar o fator já usado em lançamentos (RF-04; DT-45).
    /// A substituição é feita criando um novo fator a partir da data seguinte.
    /// </summary>
    public void Encerrar(DateOnly vigenteAte)
    {
        if (vigenteAte < VigenteDe)
        {
            throw new ArgumentException(
                "O fim da vigência não pode ser anterior ao início.",
                nameof(vigenteAte));
        }

        if (VigenteAte == vigenteAte)
        {
            return;
        }

        VigenteAte = vigenteAte;
    }
}

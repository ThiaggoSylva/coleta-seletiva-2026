using ColetaSeletiva.Domain.Entidades;

namespace ColetaSeletiva.Domain.Pontuacao;

/// <summary>
/// Fator de pontos por unidade de um tipo de resíduo habilitado, com vigência
/// (RF-04; RN-01; DT-25). O fator vigente é copiado no lançamento de crédito.
/// </summary>
public sealed class FatorDePontos : IEntidadeDaOrganizacao
{
    private FatorDePontos()
    {
    }

    private FatorDePontos(
        Guid id,
        Guid organizacaoId,
        Guid tipoResiduoId,
        decimal pontosPorUnidade,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset agora)
    {
        Id = id;
        OrganizacaoId = organizacaoId;
        TipoResiduoId = tipoResiduoId;
        PontosPorUnidade = pontosPorUnidade;
        VigenteDe = vigenteDe;
        VigenteAte = vigenteAte;
        CriadoEmUtc = agora.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid OrganizacaoId { get; private set; }

    public Guid TipoResiduoId { get; private set; }

    /// <summary>Pontos por unidade de medida do tipo, com até três casas.</summary>
    public decimal PontosPorUnidade { get; private set; }

    public DateOnly VigenteDe { get; private set; }

    public DateOnly? VigenteAte { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    Guid? IEntidadeDaOrganizacao.OrganizacaoId
    {
        get => OrganizacaoId == Guid.Empty ? null : OrganizacaoId;
        set => OrganizacaoId = value
            ?? throw new ArgumentNullException(
                nameof(value),
                "A organização do fator é obrigatória.");
    }

    public bool VigenteEm(DateOnly data) =>
        data >= VigenteDe && (VigenteAte is null || data <= VigenteAte.Value);

    public static FatorDePontos Criar(
        Guid organizacaoId,
        Guid tipoResiduoId,
        decimal pontosPorUnidade,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset agora)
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

        if (decimal.Round(pontosPorUnidade, 3) != pontosPorUnidade || pontosPorUnidade <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pontosPorUnidade),
                pontosPorUnidade,
                "O fator deve ser positivo, com até três casas decimais.");
        }

        if (vigenteAte is DateOnly ate && ate < vigenteDe)
        {
            throw new ArgumentException(
                "O fim da vigência não pode ser anterior ao início.",
                nameof(vigenteAte));
        }

        return new FatorDePontos(
            Guid.NewGuid(),
            organizacaoId,
            tipoResiduoId,
            pontosPorUnidade,
            vigenteDe,
            vigenteAte,
            agora);
    }
}

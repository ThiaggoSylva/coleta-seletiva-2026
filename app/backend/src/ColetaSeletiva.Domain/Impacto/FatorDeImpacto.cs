namespace ColetaSeletiva.Domain.Impacto;

/// <summary>
/// Fator de impacto ambiental global e versionado por tipo de resíduo (RF-17; RN-09; DT-30).
/// O fator nunca é editado: corrigir exige encerrar a vigência e criar uma nova versão.
/// </summary>
public sealed class FatorDeImpacto
{
    public const decimal ValorMaximo = 999_999_999.999999m;
    public const int UnidadeMaxLength = 30;
    public const int FonteMaxLength = 200;
    public const int VersaoMaxima = 999_999;

    private FatorDeImpacto()
    {
    }

    private FatorDeImpacto(
        Guid id,
        Guid tipoResiduoId,
        decimal valor,
        string unidade,
        string fonte,
        int versao,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset criadoEmUtc)
    {
        Id = id;
        TipoResiduoId = tipoResiduoId;
        Valor = valor;
        Unidade = unidade;
        Fonte = fonte;
        Versao = versao;
        VigenteDe = vigenteDe;
        VigenteAte = vigenteAte;
        CriadoEmUtc = criadoEmUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid TipoResiduoId { get; private set; }

    /// <summary>Impacto por unidade do tipo, com seis casas.</summary>
    public decimal Valor { get; private set; }

    /// <summary>Unidade do fator, como kgCO2e/kg; valores de unidades diferentes não são somados.</summary>
    public string Unidade { get; private set; } = string.Empty;

    public string Fonte { get; private set; } = string.Empty;

    public int Versao { get; private set; }

    public DateOnly VigenteDe { get; private set; }

    public DateOnly? VigenteAte { get; private set; }

    public DateTimeOffset CriadoEmUtc { get; private set; }

    public static FatorDeImpacto Criar(
        Guid tipoResiduoId,
        decimal valor,
        string unidade,
        string fonte,
        int versao,
        DateOnly vigenteDe,
        DateOnly? vigenteAte,
        DateTimeOffset criadoEmUtc)
    {
        if (tipoResiduoId == Guid.Empty)
        {
            throw new ArgumentException(
                "O tipo de resíduo é obrigatório.",
                nameof(tipoResiduoId));
        }

        if (valor <= 0 || valor > ValorMaximo)
        {
            throw new ArgumentOutOfRangeException(
                nameof(valor),
                valor,
                $"O fator de impacto deve ser positivo e menor que {ValorMaximo}.");
        }

        if (decimal.Round(valor, 6) != valor)
        {
            throw new ArgumentException(
                "O fator de impacto aceita no máximo seis casas decimais.",
                nameof(valor));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(unidade);
        ArgumentException.ThrowIfNullOrWhiteSpace(fonte);

        var unidadeNormalizada = unidade.Trim();
        if (unidadeNormalizada.Length > UnidadeMaxLength)
        {
            throw new ArgumentException(
                $"A unidade deve ter no máximo {UnidadeMaxLength} caracteres.",
                nameof(unidade));
        }

        var fonteNormalizada = fonte.Trim();
        if (fonteNormalizada.Length > FonteMaxLength)
        {
            throw new ArgumentException(
                $"A fonte deve ter no máximo {FonteMaxLength} caracteres.",
                nameof(fonte));
        }

        if (versao is < 1 or > VersaoMaxima)
        {
            throw new ArgumentOutOfRangeException(
                nameof(versao),
                versao,
                $"A versão deve estar entre 1 e {VersaoMaxima}.");
        }

        if (vigenteAte is DateOnly fim && fim < vigenteDe)
        {
            throw new ArgumentException(
                "O fim da vigência não pode ser anterior ao início.",
                nameof(vigenteAte));
        }

        return new FatorDeImpacto(
            Guid.NewGuid(),
            tipoResiduoId,
            valor,
            unidadeNormalizada,
            fonteNormalizada,
            versao,
            vigenteDe,
            vigenteAte,
            criadoEmUtc);
    }

    public bool VigenteEm(DateOnly data) =>
        data >= VigenteDe && (VigenteAte is null || data <= VigenteAte);

    /// <summary>Encerra a vigência sem alterar o valor já usado em estimativas (DT-30).</summary>
    public void Encerrar(DateOnly vigenteAte)
    {
        if (vigenteAte < VigenteDe)
        {
            throw new ArgumentException(
                "O fim da vigência não pode ser anterior ao início.",
                nameof(vigenteAte));
        }

        VigenteAte = vigenteAte;
    }
}

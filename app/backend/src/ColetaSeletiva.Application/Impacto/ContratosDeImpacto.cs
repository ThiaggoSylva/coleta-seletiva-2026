namespace ColetaSeletiva.Application.Impacto;

public sealed record FatorDeImpactoResposta(
    Guid Id,
    Guid TipoResiduoId,
    string TipoNome,
    string TipoUnidade,
    decimal Valor,
    string Unidade,
    string Fonte,
    int Versao,
    DateOnly VigenteDe,
    DateOnly? VigenteAte,
    DateTimeOffset CriadoEmUtc);

public sealed record DefinirFatorDeImpactoEntrada(
    Guid TipoResiduoId,
    decimal Valor,
    string Unidade,
    string Fonte,
    int Versao,
    DateOnly VigenteDe,
    DateOnly? VigenteAte);

public sealed record ItemDeImpactoResposta(
    Guid TipoResiduoId,
    string TipoNome,
    string Unidade,
    decimal Quantidade,
    decimal Fator,
    decimal Impacto,
    string Fonte,
    int Versao);

public sealed record TotalDeImpactoPorUnidade(string Unidade, decimal Impacto);

/// <summary>
/// Estimativa de impacto por período, sempre identificada como estimativa e com fonte e
/// versão dos fatores usados (RF-18; RN-09; RNF-07; DT-30).
/// </summary>
public sealed record RelatorioDeImpactoResposta(
    DateOnly De,
    DateOnly Ate,
    IReadOnlyList<ItemDeImpactoResposta> Itens,
    IReadOnlyList<TotalDeImpactoPorUnidade> Totais,
    IReadOnlyList<string> TiposSemFator,
    string Aviso = RelatorioDeImpactoResposta.AvisoPadrao)
{
    public const string AvisoPadrao =
        "Estimativa calculada a partir dos volumes registrados e do fator vigente na data de "
        + "cada registro. Não representa medição ou certificação de impacto.";
}

public sealed record OrganizacaoPublicaResposta(
    Guid Id,
    string Nome,
    string Tipo,
    bool Verificada,
    bool TransparenciaDeImpacto);

public sealed record TransparenciaDaOrganizacaoResposta(
    Guid OrganizacaoId,
    string Nome,
    bool Verificada,
    RelatorioDeImpactoResposta Impacto);

public sealed record DefinirImpactoPublicoEntrada(bool ImpactoPublico);

public sealed record ImpactoPublicoResposta(bool ImpactoPublico, DateTimeOffset AtualizadoEmUtc);

public interface IFatoresDeImpacto
{
    Task<IReadOnlyList<FatorDeImpactoResposta>> ListarAsync(
        CancellationToken cancellationToken = default);

    Task<FluentResults.Result<FatorDeImpactoResposta>> DefinirAsync(
        DefinirFatorDeImpactoEntrada entrada,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);
}

public interface IImpactoAmbiental
{
    Task<RelatorioDeImpactoResposta> CalcularAsync(
        Guid organizacaoId,
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default);
}

public interface IOrganizacoesPublicas
{
    Task<IReadOnlyList<OrganizacaoPublicaResposta>> ListarAsync(
        CancellationToken cancellationToken = default);

    Task<TransparenciaDaOrganizacaoResposta?> ObterTransparenciaAsync(
        Guid organizacaoId,
        DateOnly de,
        DateOnly ate,
        CancellationToken cancellationToken = default);
}

public interface IPublicacaoDeImpacto
{
    Task<ImpactoPublicoResposta?> ObterAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default);

    Task<FluentResults.Result<ImpactoPublicoResposta>> DefinirAsync(
        Guid organizacaoId,
        bool impactoPublico,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default);
}

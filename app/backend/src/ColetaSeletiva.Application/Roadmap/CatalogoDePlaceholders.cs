namespace ColetaSeletiva.Application.Roadmap;

/// <summary>
/// Item do catálogo estático de módulos anunciados como "em breve".
/// Não contém dados pessoais nem identificadores de organização (RNF-10).
/// </summary>
public sealed record ModuloEmBreve(
    string Id,
    string Titulo,
    string Descricao,
    string Fase,
    string Rota,
    string Situacao);

public interface ICatalogoDePlaceholders
{
    IReadOnlyList<ModuloEmBreve> Listar();

    ModuloEmBreve? ObterPorId(string id);
}

/// <summary>
/// Fonte canônica dos placeholders de roadmap (DT-38). A F10 entregou a transparência de
/// impacto, último módulo anunciado, então o catálogo fica vazio; o índice continua
/// público e responde 200 com lista vazia.
/// </summary>
public sealed class CatalogoDePlaceholders : ICatalogoDePlaceholders
{
    public const string SituacaoEmBreve = "em_breve";

    private static readonly IReadOnlyList<ModuloEmBreve> Modulos = [];

    public IReadOnlyList<ModuloEmBreve> Listar() => Modulos;

    public ModuloEmBreve? ObterPorId(string id)
    {
        return Modulos.FirstOrDefault(modulo => string.Equals(modulo.Id, id, StringComparison.Ordinal));
    }
}

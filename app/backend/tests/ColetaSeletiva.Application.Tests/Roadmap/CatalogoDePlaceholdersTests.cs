using ColetaSeletiva.Application.Roadmap;

namespace ColetaSeletiva.Application.Tests.Roadmap;

[TestClass]
public sealed class CatalogoDePlaceholdersTests
{
    private readonly ICatalogoDePlaceholders _catalogo = new CatalogoDePlaceholders();

    [TestMethod]
    public void Catalogo_fica_vazio_depois_da_entrega_da_F10()
    {
        Assert.IsEmpty(_catalogo.Listar());
    }

    [TestMethod]
    public void Catalogo_nao_expõe_campos_de_dados_pessoais_ou_de_organizacao()
    {
        var permitidos = new[]
        {
            nameof(ModuloEmBreve.Id),
            nameof(ModuloEmBreve.Titulo),
            nameof(ModuloEmBreve.Descricao),
            nameof(ModuloEmBreve.Fase),
            nameof(ModuloEmBreve.Rota),
            nameof(ModuloEmBreve.Situacao),
        };

        var propriedades = typeof(ModuloEmBreve)
            .GetProperties()
            .Select(propriedade => propriedade.Name)
            .ToArray();

        CollectionAssert.AreEquivalent(permitidos, propriedades);
    }

    [TestMethod]
    public void Consulta_por_id_devolve_nulo_sem_ecoar_entrada()
    {
        Assert.IsNull(_catalogo.ObterPorId("transparencia-impacto"));
        Assert.IsNull(_catalogo.ObterPorId("modulo-inexistente"));
        Assert.IsNull(_catalogo.ObterPorId(string.Empty));
    }

    [TestMethod]
    public void Handler_de_consulta_devolve_o_catalogo_sem_efeito_colateral()
    {
        var handler = new ConsultarPlaceholdersHandler(_catalogo);

        var modulos = handler.Listar();

        Assert.IsEmpty(modulos);
        Assert.IsNull(handler.ObterPorId("transparencia-impacto"));
        Assert.AreSame(_catalogo.Listar(), modulos);
    }
}

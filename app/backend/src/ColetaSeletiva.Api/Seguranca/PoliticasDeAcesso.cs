namespace ColetaSeletiva.Api.Seguranca;

public static class PoliticasDeAcesso
{
    public const string SomenteAdministrador = "somente-administrador";

    /// <summary>Papel global da plataforma, sem organização (RF-20; DT-31).</summary>
    public const string SomenteAdministradorDaPlataforma = "somente-administrador-da-plataforma";
    public const string SomenteEquipeDaOrganizacao = "somente-equipe-da-organizacao";
    public const string SomenteCidadao = "somente-cidadao";
    public const string SomenteColetor = "somente-coletor";
}

namespace ColetaSeletiva.Domain.Identidade;

public static class Papeis
{
    public const string Administrador = "Administrador";
    public const string Operador = "Operador";
    public const string Cidadao = "Cidadao";
    public const string Coletor = "Coletor";

    /// <summary>
    /// Papel global da plataforma, sem organização e sem acesso a dados pessoais de
    /// cidadãos (RF-20; DT-31).
    /// </summary>
    public const string AdministradorDaPlataforma = "AdministradorDaPlataforma";

    public static IReadOnlyList<string> Todos { get; } =
        [Administrador, Operador, Cidadao, Coletor, AdministradorDaPlataforma];
}

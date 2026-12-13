namespace ColetaSeletiva.Application.Seguranca;

public interface ITenantContext
{
    bool Autenticado { get; }

    bool EscopoValido { get; }

    bool EhCidadao { get; }

    /// <summary>Papel global da plataforma, sem organização (RF-20; DT-31).</summary>
    bool EhAdministradorDaPlataforma => false;

    Guid? UsuarioId { get; }

    Guid? OrganizacaoId { get; }
}

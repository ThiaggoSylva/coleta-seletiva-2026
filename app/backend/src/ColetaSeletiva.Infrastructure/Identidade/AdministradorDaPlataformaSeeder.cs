using ColetaSeletiva.Domain.Identidade;
using Microsoft.AspNetCore.Identity;

namespace ColetaSeletiva.Infrastructure.Identidade;

/// <summary>
/// Provisiona o primeiro Administrador da plataforma por configuração, sem rota pública
/// e sem organização (RF-20; DT-31). Se as variáveis não estiverem definidas, não cria nada.
/// </summary>
public static class AdministradorDaPlataformaSeeder
{
    public static async Task GarantirAdministradorAsync(
        UserManager<Usuario> userManager,
        string? email,
        string? senha)
    {
        ArgumentNullException.ThrowIfNull(userManager);

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            return;
        }

        var emailNormalizado = email.Trim();
        var existente = await userManager.FindByEmailAsync(emailNormalizado);

        if (existente is not null)
        {
            if (!await userManager.IsInRoleAsync(existente, Papeis.AdministradorDaPlataforma))
            {
                var atribuicao = await userManager.AddToRoleAsync(
                    existente,
                    Papeis.AdministradorDaPlataforma);

                if (!atribuicao.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Não foi possível atribuir o papel de Administrador da plataforma.");
                }
            }

            return;
        }

        var usuario = new Usuario
        {
            Email = emailNormalizado,
            UserName = emailNormalizado,
            Nome = "Administrador da plataforma",
            EmailConfirmed = true,
            Ativo = true,
            TrocaSenhaPendente = true,
            OrganizacaoId = null,
            CriadoEmUtc = DateTimeOffset.UtcNow,
            AtualizadoEmUtc = DateTimeOffset.UtcNow,
        };

        var criacao = await userManager.CreateAsync(usuario, senha);
        if (!criacao.Succeeded)
        {
            var codigos = string.Join(", ", criacao.Errors.Select(erro => erro.Code));
            throw new InvalidOperationException(
                $"Não foi possível criar o Administrador da plataforma: {codigos}.");
        }

        var papel = await userManager.AddToRoleAsync(
            usuario,
            Papeis.AdministradorDaPlataforma);

        if (!papel.Succeeded)
        {
            throw new InvalidOperationException(
                "Não foi possível atribuir o papel de Administrador da plataforma.");
        }
    }
}

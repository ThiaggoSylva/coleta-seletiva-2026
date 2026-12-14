using ColetaSeletiva.Application.Acesso.Sessao;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Infrastructure.Identidade;
using FluentResults;
using Microsoft.AspNetCore.Identity;

namespace ColetaSeletiva.Infrastructure.Acesso;

internal sealed class AutenticacaoDeContas : IAutenticacaoDeContas
{
    private readonly UserManager<Usuario> _usuarios;

    public AutenticacaoDeContas(UserManager<Usuario> usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<Result<ContaAutenticada>> AutenticarAsync(
        string identificador,
        string senha,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identificador);
        ArgumentNullException.ThrowIfNull(senha);

        var identificadorNormalizado = identificador.Trim();
        var usuario = await LocalizarAsync(identificadorNormalizado);
        string? motivo = null;
        if (usuario is null)
        {
            motivo = $"null ident={identificadorNormalizado}";
        }
        else if (!usuario.Ativo)
        {
            motivo = $"inativo id={usuario.Id}";
        }
        else if (!await _usuarios.CheckPasswordAsync(usuario, senha))
        {
            motivo = $"senha id={usuario.Id}";
        }
        else
        {
            var contaTmp = await MontarContaAsync(usuario);
            if (contaTmp is null)
            {
                var roles = await _usuarios.GetRolesAsync(usuario);
                motivo = $"montar-null id={usuario.Id} roles={string.Join(',', roles)} org={usuario.OrganizacaoId}";
            }
            else
            {
                var entrouPorEmail = string.Equals(
                    usuario.Email,
                    identificadorNormalizado,
                    StringComparison.OrdinalIgnoreCase);
                if (contaTmp.Papel == Papeis.Cidadao && !entrouPorEmail)
                {
                    motivo = $"cidadao-nao-email id={usuario.Id} email={usuario.Email} ident={identificadorNormalizado}";
                }
            }
        }

        if (motivo is not null)
        {
            if (identificadorNormalizado.Contains("cidadao", StringComparison.OrdinalIgnoreCase)
                && identificadorNormalizado.Contains("@", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"AUTHDBG {motivo}");
            }
            return FalhaComCredenciais();
        }

        var conta = await MontarContaAsync(usuario!);

        var entrouPorEmail2 = string.Equals(
            usuario!.Email,
            identificadorNormalizado,
            StringComparison.OrdinalIgnoreCase);

        if (conta!.Papel == Papeis.Cidadao && !entrouPorEmail2)
        {
            return FalhaComCredenciais();
        }

        return Result.Ok(conta);
    }

    public async Task<Result<ContaAutenticada>> ObterPorUsuarioIdAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null)
        {
            return Result.Fail<ContaAutenticada>(
                new ErroNaoAutenticado(MensagensDeSessao.SessaoInvalida));
        }

        var conta = await MontarContaAsync(usuario);
        if (conta is null)
        {
            return Result.Fail<ContaAutenticada>(
                new ErroNaoAutenticado(MensagensDeSessao.SessaoInvalida));
        }

        return Result.Ok(conta);
    }

    private async Task<Usuario?> LocalizarAsync(string identificador)
    {
        var porEmail = await _usuarios.FindByEmailAsync(identificador);
        if (porEmail is not null)
        {
            return porEmail;
        }

        return await _usuarios.FindByNameAsync(identificador);
    }

    private async Task<ContaAutenticada?> MontarContaAsync(Usuario usuario)
    {
        var papeis = await _usuarios.GetRolesAsync(usuario);
        var papel = Papeis.Todos.FirstOrDefault(papeis.Contains);
        if (papel is null)
        {
            return null;
        }

        if (papel == Papeis.Cidadao)
        {
            if (usuario.OrganizacaoId is not null)
            {
                return null;
            }
        }
        else if (papel == Papeis.AdministradorDaPlataforma)
        {
            // O papel global da plataforma não tem organização (RF-20; DT-31).
            if (usuario.OrganizacaoId is not null)
            {
                return null;
            }
        }
        else if (usuario.OrganizacaoId is null)
        {
            return null;
        }

        return new ContaAutenticada(
            Id: usuario.Id,
            Nome: usuario.Nome,
            Email: usuario.Email ?? string.Empty,
            Papel: papel,
            OrganizacaoId: usuario.OrganizacaoId,
            TrocaSenhaPendente: usuario.TrocaSenhaPendente,
            Ativa: usuario.Ativo,
            TwoFactorEnabled: usuario.TwoFactorEnabled);
    }

    public async Task<Result<bool>> VerificarSegundoFatorAsync(
        Guid usuarioId,
        string? codigoTotp,
        string? codigoRecuperacao,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null || !usuario.Ativo)
        {
            return Result.Fail<bool>(new ErroNaoAutenticado(MensagensDeSessao.CredenciaisInvalidas));
        }

        if (!usuario.TwoFactorEnabled)
        {
            return Result.Ok(true);
        }

        var valido = false;
        if (!string.IsNullOrWhiteSpace(codigoTotp))
        {
            valido = await _usuarios.VerifyTwoFactorTokenAsync(
                usuario,
                "Authenticator",
                codigoTotp.Trim());
        }

        if (!valido && !string.IsNullOrWhiteSpace(codigoRecuperacao))
        {
            var resgate = await _usuarios.RedeemTwoFactorRecoveryCodeAsync(
                usuario,
                codigoRecuperacao.Trim());
            valido = resgate.Succeeded;
        }

        if (!valido)
        {
            return Result.Fail<bool>(
                new ErroNaoAutenticado(MensagensDeSessao.CredenciaisInvalidas));
        }

        return Result.Ok(true);
    }

    private static Result<ContaAutenticada> FalhaComCredenciais()
    {
        return Result.Fail<ContaAutenticada>(
            new ErroNaoAutenticado(MensagensDeSessao.CredenciaisInvalidas));
    }
}

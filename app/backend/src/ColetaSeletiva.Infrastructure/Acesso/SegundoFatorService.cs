using ColetaSeletiva.Application.Acesso.SegundoFator;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Infrastructure.Identidade;
using FluentResults;
using Microsoft.AspNetCore.Identity;
using System.Net;

namespace ColetaSeletiva.Infrastructure.Acesso;

internal sealed class SegundoFatorService : ISegundoFatorDeContas
{
    private const string ProvedorAutenticador = "Authenticator";
    private const string Emissor = "Coleta Seletiva";

    private readonly UserManager<Usuario> _usuarios;

    public SegundoFatorService(UserManager<Usuario> usuarios)
    {
        _usuarios = usuarios;
    }

    public async Task<Result<HabilitarSegundoFatorResposta>> HabilitarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null || usuario.OrganizacaoId is null)
        {
            return Result.Fail<HabilitarSegundoFatorResposta>(
                new ErroDeAcessoNegado("O segundo fator é exclusivo de contas de organização."));
        }

        if (await _usuarios.GetTwoFactorEnabledAsync(usuario))
        {
            return Result.Fail<HabilitarSegundoFatorResposta>(
                new ErroDeConflito(
                    "segundo_fator_ja_ativo",
                    "Revogue o segundo fator antes de gerar uma nova chave."));
        }

        var reset = await _usuarios.ResetAuthenticatorKeyAsync(usuario);
        if (!reset.Succeeded)
        {
            return Result.Fail<HabilitarSegundoFatorResposta>(
                reset.Errors.Select(erro => new ErroDeValidacao(erro.Code, erro.Description)));
        }

        var segredo = await _usuarios.GetAuthenticatorKeyAsync(usuario);
        if (string.IsNullOrWhiteSpace(segredo))
        {
            return Result.Fail<HabilitarSegundoFatorResposta>(
                new ErroInterno("Não foi possível gerar o segredo do segundo fator."));
        }

        var conta = WebUtility.UrlEncode(usuario.Email ?? usuario.UserName ?? usuarioId.ToString());
        var emissor = WebUtility.UrlEncode(Emissor);
        var uri = $"otpauth://totp/{emissor}:{conta}?secret={segredo}&issuer={emissor}&digits=6";

        return Result.Ok(new HabilitarSegundoFatorResposta(
            Segredo: segredo,
            Chave: segredo,
            Secret: segredo,
            UriDeProvisionamento: uri,
            Uri: uri,
            OtpauthUri: uri));
    }

    public async Task<Result<CodigosRecuperacaoResposta>> ConfirmarAsync(
        Guid usuarioId,
        string codigo,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null || usuario.OrganizacaoId is null)
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeAcessoNegado("O segundo fator é exclusivo de contas de organização."));
        }

        var segredo = await _usuarios.GetAuthenticatorKeyAsync(usuario);
        if (string.IsNullOrWhiteSpace(segredo))
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeValidacao("codigo", "Habilite o segundo fator antes de confirmar."));
        }

        var valido = await _usuarios.VerifyTwoFactorTokenAsync(usuario, ProvedorAutenticador, codigo);
        if (!valido)
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeValidacao("codigo", "Código de verificação inválido."));
        }

        var ativacao = await _usuarios.SetTwoFactorEnabledAsync(usuario, true);
        if (!ativacao.Succeeded)
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                ativacao.Errors.Select(erro => new ErroDeValidacao(erro.Code, erro.Description)));
        }

        var codes = await _usuarios.GenerateNewTwoFactorRecoveryCodesAsync(usuario, 10);
        var lista = codes?.ToList() ?? new List<string>();

        return Result.Ok(new CodigosRecuperacaoResposta(
            CodigosRecuperacao: lista,
            RecoveryCodes: lista,
            Codigos: lista));
    }

    public async Task<Result> RevogarAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null || usuario.OrganizacaoId is null)
        {
            return Result.Fail(new ErroDeAcessoNegado("O segundo fator é exclusivo de contas de organização."));
        }

        var desativacao = await _usuarios.SetTwoFactorEnabledAsync(usuario, false);
        if (!desativacao.Succeeded)
        {
            return Result.Fail(desativacao.Errors.Select(erro => new ErroDeValidacao(erro.Code, erro.Description)));
        }

        await _usuarios.ResetAuthenticatorKeyAsync(usuario);

        try
        {
            await _usuarios.GenerateNewTwoFactorRecoveryCodesAsync(usuario, 0);
        }
        catch (NotSupportedException)
        {
            // Provedor de códigos de recuperação indisponível; a desativação já invalida o uso.
        }
        catch (ArgumentException)
        {
            // Alguns provedores não aceitam zero; a desativação já invalida o uso.
        }

        return Result.Ok();
    }

    public async Task<Result<CodigosRecuperacaoResposta>> RegenerarCodigosAsync(
        Guid usuarioId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId.ToString());
        if (usuario is null || usuario.OrganizacaoId is null)
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeAcessoNegado("O segundo fator é exclusivo de contas de organização."));
        }

        if (!await _usuarios.GetTwoFactorEnabledAsync(usuario))
        {
            return Result.Fail<CodigosRecuperacaoResposta>(
                new ErroDeConflito("segundo_fator_inativo", "O segundo fator não está ativo."));
        }

        var codes = await _usuarios.GenerateNewTwoFactorRecoveryCodesAsync(usuario, 10);
        var lista = codes?.ToList() ?? new List<string>();

        return Result.Ok(new CodigosRecuperacaoResposta(
            CodigosRecuperacao: lista,
            RecoveryCodes: lista,
            Codigos: lista));
    }
}

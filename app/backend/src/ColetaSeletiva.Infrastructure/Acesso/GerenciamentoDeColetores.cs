using ColetaSeletiva.Application.Acesso;
using ColetaSeletiva.Application.Acesso.Coletores;
using ColetaSeletiva.Application.Acesso.Sessao;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Infrastructure.Identidade;
using FluentResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Acesso;

internal sealed class GerenciamentoDeColetores : IGerenciamentoDeColetores
{
    private readonly UserManager<Usuario> _usuarios;
    private readonly ICadastroDeContas _contas;
    private readonly UnicidadeDeContas _unicidade;
    private readonly IRepositorioDeRefreshTokens _refreshTokens;
    private readonly TimeProvider _relogio;

    public GerenciamentoDeColetores(
        UserManager<Usuario> usuarios,
        ICadastroDeContas contas,
        UnicidadeDeContas unicidade,
        IRepositorioDeRefreshTokens refreshTokens,
        TimeProvider relogio)
    {
        _usuarios = usuarios;
        _contas = contas;
        _unicidade = unicidade;
        _refreshTokens = refreshTokens;
        _relogio = relogio;
    }

    public async Task<Result<ContaDeColetor>> CriarAsync(
        Guid organizacaoId,
        CriarColetorEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);
        ArgumentOutOfRangeException.ThrowIfEqual(organizacaoId, Guid.Empty);

        var conta = new ContaNova(
            Nome: entrada.Nome.Trim(),
            Usuario: entrada.Usuario.Trim(),
            Email: entrada.Email.Trim(),
            Telefone: null,
            Senha: entrada.Senha,
            OrganizacaoId: organizacaoId,
            TrocaSenhaPendente: true);

        var criacao = await _contas.CriarAsync(
            conta,
            Papeis.Coletor,
            cancellationToken);

        if (criacao.IsFailed)
        {
            return Result.Fail<ContaDeColetor>(criacao.Errors);
        }

        var coletor = await ObterColetorAsync(
            organizacaoId,
            criacao.Value,
            cancellationToken);

        if (coletor is null)
        {
            throw new InvalidOperationException(
                "A conta de coletor criada não pôde ser recuperada.");
        }

        return Result.Ok(Mapear(coletor));
    }

    public async Task<Result<ContaDeColetor>> ObterAsync(
        Guid organizacaoId,
        Guid coletorId,
        CancellationToken cancellationToken = default)
    {
        var coletor = await ObterColetorAsync(
            organizacaoId,
            coletorId,
            cancellationToken);

        return coletor is null
            ? Result.Fail<ContaDeColetor>(ColetorNaoEncontrado())
            : Result.Ok(Mapear(coletor));
    }

    public async Task<Result<IReadOnlyList<ContaDeColetor>>> ListarAsync(
        Guid organizacaoId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var coletores = await _usuarios.GetUsersInRoleAsync(Papeis.Coletor);

        return Result.Ok<IReadOnlyList<ContaDeColetor>>(
            coletores
                .Where(coletor => coletor.OrganizacaoId == organizacaoId)
                .OrderBy(coletor => coletor.Nome, StringComparer.OrdinalIgnoreCase)
                .Select(Mapear)
                .ToList());
    }

    public async Task<Result<ContaDeColetor>> AtualizarAsync(
        Guid organizacaoId,
        Guid coletorId,
        EditarColetorEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var coletor = await ObterColetorAsync(
            organizacaoId,
            coletorId,
            cancellationToken);

        if (coletor is null)
        {
            return Result.Fail<ContaDeColetor>(ColetorNaoEncontrado());
        }

        var conflitos = await _unicidade.VerificarAsync(
            entrada.Usuario,
            entrada.Email,
            coletor.Id,
            cancellationToken);

        if (conflitos.Count > 0)
        {
            return Result.Fail<ContaDeColetor>(conflitos);
        }

        coletor.Nome = entrada.Nome.Trim();
        coletor.UserName = entrada.Usuario.Trim();
        coletor.Email = entrada.Email.Trim();
        coletor.AtualizadoEmUtc = _relogio.GetUtcNow();

        IdentityResult atualizacao;
        try
        {
            atualizacao = await _usuarios.UpdateAsync(coletor);
        }
        catch (DbUpdateException excecao) when (UnicidadeDeContas.EhViolacaoDeUnicidade(excecao))
        {
            return Result.Fail<ContaDeColetor>(
                new ErroDeConflito(
                    CodigosDeErro.UsuarioEmUso,
                    "O usuário ou e-mail informado já está em uso."));
        }

        if (!atualizacao.Succeeded)
        {
            return Result.Fail<ContaDeColetor>(
                MapeamentoDeErrosIdentity.MapearVarios(atualizacao.Errors.ToList()));
        }

        return Result.Ok(Mapear(coletor));
    }

    public async Task<Result<ContaDeColetor>> InativarAsync(
        Guid organizacaoId,
        Guid coletorId,
        CancellationToken cancellationToken = default)
    {
        var coletor = await ObterColetorAsync(
            organizacaoId,
            coletorId,
            cancellationToken);

        if (coletor is null)
        {
            return Result.Fail<ContaDeColetor>(ColetorNaoEncontrado());
        }

        var agora = _relogio.GetUtcNow();
        coletor.Ativo = false;
        coletor.AtualizadoEmUtc = agora;

        var atualizacao = await _usuarios.UpdateAsync(coletor);
        if (!atualizacao.Succeeded)
        {
            return Result.Fail<ContaDeColetor>(
                MapeamentoDeErrosIdentity.MapearVarios(atualizacao.Errors.ToList()));
        }

        await _refreshTokens.RevogarTodasAsync(
            coletor.Id,
            agora,
            cancellationToken);

        return Result.Ok(Mapear(coletor));
    }

    private async Task<Usuario?> ObterColetorAsync(
        Guid organizacaoId,
        Guid coletorId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var coletor = await _usuarios.FindByIdAsync(coletorId.ToString());
        if (coletor is null || coletor.OrganizacaoId != organizacaoId)
        {
            return null;
        }

        var papeis = await _usuarios.GetRolesAsync(coletor);

        return papeis.Count == 1 && papeis[0] == Papeis.Coletor
            ? coletor
            : null;
    }

    private static ContaDeColetor Mapear(Usuario coletor)
    {
        return new ContaDeColetor(
            Id: coletor.Id,
            Nome: coletor.Nome,
            Usuario: coletor.UserName ?? string.Empty,
            Email: coletor.Email ?? string.Empty,
            Ativo: coletor.Ativo,
            TrocaSenhaPendente: coletor.TrocaSenhaPendente);
    }

    private static ErroNaoEncontrado ColetorNaoEncontrado()
    {
        return new ErroNaoEncontrado("Coletor não encontrado.");
    }
}

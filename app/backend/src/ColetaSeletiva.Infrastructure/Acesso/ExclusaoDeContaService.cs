using ColetaSeletiva.Application.Acesso.ExclusaoDeConta;
using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Acesso.Sessao;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Acesso;

internal sealed class ExclusaoDeContaService : IExclusaoDeConta
{
    private readonly UserManager<Usuario> _usuarios;
    private readonly ColetaSeletivaDbContext _contexto;
    private readonly IRepositorioDeRefreshTokens _refreshTokens;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;

    public ExclusaoDeContaService(
        UserManager<Usuario> usuarios,
        ColetaSeletivaDbContext contexto,
        IRepositorioDeRefreshTokens refreshTokens,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio)
    {
        _usuarios = usuarios;
        _contexto = contexto;
        _refreshTokens = refreshTokens;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
    }

    public async Task<Result> ExcluirAsync(
        Guid cidadaoId,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _usuarios.FindByIdAsync(cidadaoId.ToString());
        if (usuario is null || usuario.OrganizacaoId is not null)
        {
            return Result.Fail(new ErroNaoEncontrado("Conta do cidadão não encontrada."));
        }

        var temSolicitacaoAberta = await _contexto.SolicitacoesDeRetirada
            .IgnoreQueryFilters()
            .AnyAsync(
                solicitacao => solicitacao.CidadaoId == cidadaoId
                    && (solicitacao.Estado == EstadoSolicitacao.Solicitada
                        || solicitacao.Estado == EstadoSolicitacao.Agendada),
                cancellationToken);

        if (temSolicitacaoAberta)
        {
            return Result.Fail(new ErroDeConflito(
                "conta_exclusao_bloqueada",
                "Não é possível excluir a conta enquanto houver solicitação em andamento."));
        }

        var agora = _relogio.GetUtcNow();
        var emailSintetico = $"anonimizado+{cidadaoId:N}@anonimizado.local";

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        try
        {
            await _usuarios.SetUserNameAsync(usuario, emailSintetico);
            await _usuarios.SetEmailAsync(usuario, emailSintetico);

            usuario.Nome = "Anonimizado";
            usuario.Telefone = null;
            usuario.Ativo = false;
            usuario.TrocaSenhaPendente = false;
            usuario.AtualizadoEmUtc = agora;

            var atualizacao = await _usuarios.UpdateAsync(usuario);
            if (!atualizacao.Succeeded)
            {
                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail(atualizacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.Code, erro.Description)));
            }

            var solicitacoes = await _contexto.SolicitacoesDeRetirada
                .IgnoreQueryFilters()
                .Where(solicitacao => solicitacao.CidadaoId == cidadaoId)
                .ToListAsync(cancellationToken);

            foreach (var solicitacao in solicitacoes)
            {
                solicitacao.AnonimizarDadosPessoais();
            }

            await _contexto.SaveChangesAsync(cancellationToken);

            await _refreshTokens.RevogarTodasAsync(cidadaoId, agora, cancellationToken);

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: usuario.OrganizacaoId,
                    AtorUsuarioId: cidadaoId,
                    Acao: AcoesAuditadas.ContaExcluida,
                    Entidade: EntidadesAuditadas.Usuario,
                    EntidadeId: cidadaoId,
                    CorrelacaoId: Guid.NewGuid(),
                    OcorridoEmUtc: agora),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return Result.Ok();
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

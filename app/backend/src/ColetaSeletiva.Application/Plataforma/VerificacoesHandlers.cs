using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;

namespace ColetaSeletiva.Application.Plataforma;

public sealed class ListarOrganizacoesParaVerificacaoHandler
{
    private readonly IVerificacoesDeOrganizacoes _verificacoes;

    public ListarOrganizacoesParaVerificacaoHandler(IVerificacoesDeOrganizacoes verificacoes)
    {
        _verificacoes = verificacoes;
    }

    public Task<IReadOnlyList<OrganizacaoParaVerificacaoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default) =>
        _verificacoes.ListarAsync(cancellationToken);
}

/// <summary>
/// Decide a verificação de uma organização; toda decisão é auditada com motivo
/// (RF-21; RN-10; DT-32). O Administrador da plataforma não vê dados pessoais.
/// </summary>
public sealed class DecidirVerificacaoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;
    private readonly IVerificacoesDeOrganizacoes _verificacoes;

    public DecidirVerificacaoHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IVerificacoesDeOrganizacoes verificacoes)
    {
        _tenantContext = tenantContext;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
        _verificacoes = verificacoes;
    }

    public async Task<Result<VerificacaoDecididaResposta>> ExecutarAsync(
        Guid organizacaoId,
        DecidirVerificacaoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (!_tenantContext.EhAdministradorDaPlataforma
            || _tenantContext.UsuarioId is not Guid atorId)
        {
            return Result.Fail<VerificacaoDecididaResposta>(
                new ErroDeAcessoNegado(
                    "Somente o Administrador da plataforma altera a verificação."));
        }

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da operação não pode ser vazia.",
                nameof(correlacaoId));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);

        try
        {
            var resultado = await _verificacoes.DecidirAsync(
                organizacaoId,
                entrada.Estado,
                entrada.Motivo,
                atorId,
                _relogio.GetUtcNow(),
                cancellationToken);

            if (resultado.IsFailed)
            {
                await transacao.RollbackAsync(cancellationToken);
                return resultado;
            }

            await _auditoria.RegistrarAsync(
                // A auditoria é global: o ator da plataforma não pertence à organização,
                // e a chave composta de auditoria exige ator e organização coerentes.
                // A organização afetada fica no próprio registro e no campo alterado.
                new EventoDeAuditoria(
                    OrganizacaoId: null,
                    AtorUsuarioId: atorId,
                    Acao: resultado.Value.Estado == Domain.Verificacao.EstadoDeVerificacao.Verificada
                        ? AcoesAuditadas.OrganizacaoVerificada
                        : AcoesAuditadas.VerificacaoDeOrganizacaoAlterada,
                    Entidade: EntidadesAuditadas.VerificacaoOrganizacao,
                    EntidadeId: organizacaoId,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: $"organizacaoId={organizacaoId};estado={resultado.Value.Estado};motivo={resultado.Value.Motivo}"),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return resultado;
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }
}

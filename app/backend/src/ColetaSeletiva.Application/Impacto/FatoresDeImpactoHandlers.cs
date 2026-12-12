using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using FluentResults;
using FluentValidation;

namespace ColetaSeletiva.Application.Impacto;

public sealed class DefinirFatorDeImpactoValidator : AbstractValidator<DefinirFatorDeImpactoEntrada>
{
    public DefinirFatorDeImpactoValidator()
    {
        RuleFor(entrada => entrada.TipoResiduoId)
            .NotEmpty()
            .WithMessage("O tipo de resíduo é obrigatório.");
        RuleFor(entrada => entrada.Valor)
            .GreaterThan(0)
            .WithMessage("O fator de impacto deve ser positivo.");
        RuleFor(entrada => entrada.Unidade)
            .NotEmpty()
            .MaximumLength(Domain.Impacto.FatorDeImpacto.UnidadeMaxLength)
            .WithMessage("A unidade é obrigatória e deve ter até 30 caracteres.");
        RuleFor(entrada => entrada.Fonte)
            .NotEmpty()
            .MaximumLength(Domain.Impacto.FatorDeImpacto.FonteMaxLength)
            .WithMessage("A fonte é obrigatória e deve ter até 200 caracteres.");
        RuleFor(entrada => entrada.Versao)
            .InclusiveBetween(1, Domain.Impacto.FatorDeImpacto.VersaoMaxima)
            .WithMessage("A versão deve estar entre 1 e 999999.");
        RuleFor(entrada => entrada.VigenteAte)
            .GreaterThanOrEqualTo(entrada => entrada.VigenteDe)
            .When(entrada => entrada.VigenteAte is not null)
            .WithMessage("O fim da vigência não pode ser anterior ao início.");
    }
}

public sealed class ListarFatoresDeImpactoHandler
{
    private readonly IFatoresDeImpacto _fatores;

    public ListarFatoresDeImpactoHandler(IFatoresDeImpacto fatores)
    {
        _fatores = fatores;
    }

    public Task<IReadOnlyList<FatorDeImpactoResposta>> ExecutarAsync(
        CancellationToken cancellationToken = default) =>
        _fatores.ListarAsync(cancellationToken);
}

/// <summary>
/// Mantém os fatores globais de impacto. Cada correção cria uma nova versão e encerra a
/// anterior; o fator nunca é editado (RF-17; DT-30).
/// </summary>
public sealed class DefinirFatorDeImpactoHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;
    private readonly IValidator<DefinirFatorDeImpactoEntrada> _validador;
    private readonly IFatoresDeImpacto _fatores;

    public DefinirFatorDeImpactoHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IValidator<DefinirFatorDeImpactoEntrada> validador,
        IFatoresDeImpacto fatores)
    {
        _tenantContext = tenantContext;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
        _validador = validador;
        _fatores = fatores;
    }

    public async Task<Result<FatorDeImpactoResposta>> ExecutarAsync(
        DefinirFatorDeImpactoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<FatorDeImpactoResposta>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        if (!_tenantContext.EhAdministradorDaPlataforma
            || _tenantContext.UsuarioId is not Guid atorId)
        {
            return Result.Fail<FatorDeImpactoResposta>(
                new ErroDeAcessoNegado("Somente o Administrador da plataforma define fatores."));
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
            var resultado = await _fatores.DefinirAsync(
                entrada,
                _relogio.GetUtcNow(),
                cancellationToken);

            if (resultado.IsFailed)
            {
                await transacao.RollbackAsync(cancellationToken);
                return resultado;
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: null,
                    AtorUsuarioId: atorId,
                    Acao: AcoesAuditadas.FatorDeImpactoDefinido,
                    Entidade: EntidadesAuditadas.FatorDeImpacto,
                    EntidadeId: resultado.Value.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "tipoResiduoId,valor,unidade,fonte,versao,vigenteDe,vigenteAte"),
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

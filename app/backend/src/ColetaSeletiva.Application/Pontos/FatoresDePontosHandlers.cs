using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.PerfilDaOrganizacao;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Seguranca;
using ColetaSeletiva.Domain.Pontos;
using FluentResults;
using FluentValidation;

namespace ColetaSeletiva.Application.Pontos;

public sealed class DefinirFatoresDePontosValidator : AbstractValidator<DefinirFatoresDePontosEntrada>
{
    public const int TamanhoMaximoDaListaDeFatores = 100;

    public DefinirFatoresDePontosValidator()
    {
        RuleFor(entrada => entrada.Fatores)
            .NotNull()
            .WithMessage("Informe a lista de fatores.")
            .Must(fatores => fatores.Count <= TamanhoMaximoDaListaDeFatores)
            .WithMessage(
                $"Informe no máximo {TamanhoMaximoDaListaDeFatores} fatores por requisição.");

        RuleForEach(entrada => entrada.Fatores).ChildRules(fator =>
        {
            fator.RuleFor(item => item.TipoResiduoId)
                .NotEmpty()
                .WithMessage("Tipo de resíduo inválido.");

            fator.RuleFor(item => item.Fator)
                .InclusiveBetween(0m, FatorDePontos.FatorMaximo)
                .WithMessage($"O fator deve estar entre 0 e {FatorDePontos.FatorMaximo}.");

            fator.RuleFor(item => item.Fator)
                .Must(valor => decimal.Round(valor, 3) == valor)
                .WithMessage("O fator aceita no máximo três casas decimais.");

            fator.RuleFor(item => item.VigenteDe)
                .Must(data => data != default)
                .WithMessage("Informe o início da vigência.");
        });

        RuleFor(entrada => entrada.Fatores)
            .Must(fatores => fatores
                .GroupBy(fator => fator.TipoResiduoId)
                .All(grupo => grupo.Count() == 1))
            .WithMessage("Envie um único fator por tipo de resíduo em cada requisição.")
            .When(entrada => entrada.Fatores is not null);
    }
}

/// <summary>Fatores vigentes e históricos da própria organização (RF-04; DT-45).</summary>
public sealed class ListarFatoresDePontosHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IFatoresDePontos _fatores;

    public ListarFatoresDePontosHandler(
        ITenantContext tenantContext,
        IFatoresDePontos fatores)
    {
        _tenantContext = tenantContext;
        _fatores = fatores;
    }

    public async Task<Result<IReadOnlyList<FatorDePontosResposta>>> ExecutarAsync(
        CancellationToken cancellationToken = default)
    {
        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(escopo.Errors);
        }

        var fatores = await _fatores.ListarAsync(escopo.Value.OrganizacaoId, cancellationToken);

        return Result.Ok(fatores);
    }
}

/// <summary>
/// Define o fator de um tipo habilitado, encerrando o anterior em aberto e nunca editando o
/// fator já usado em lançamentos (RF-04; RN-01; DT-45).
/// </summary>
public sealed class DefinirFatoresDePontosHandler
{
    private readonly ITenantContext _tenantContext;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly TimeProvider _relogio;
    private readonly IValidator<DefinirFatoresDePontosEntrada> _validador;
    private readonly IFatoresDePontos _fatores;

    public DefinirFatoresDePontosHandler(
        ITenantContext tenantContext,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        TimeProvider relogio,
        IValidator<DefinirFatoresDePontosEntrada> validador,
        IFatoresDePontos fatores)
    {
        _tenantContext = tenantContext;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _relogio = relogio;
        _validador = validador;
        _fatores = fatores;
    }

    public async Task<Result<IReadOnlyList<FatorDePontosResposta>>> ExecutarAsync(
        DefinirFatoresDePontosEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var validacao = await _validador.ValidateAsync(entrada, cancellationToken);
        if (!validacao.IsValid)
        {
            return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(
                validacao.Errors.Select(erro =>
                    new ErroDeValidacao(erro.PropertyName, erro.ErrorMessage)));
        }

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da operação não pode ser vazia.",
                nameof(correlacaoId));
        }

        var escopo = EscopoDaOrganizacaoHelper.Obter(_tenantContext);
        if (escopo.IsFailed)
        {
            return Result.Fail<IReadOnlyList<FatorDePontosResposta>>(escopo.Errors);
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);

        try
        {
            var resultado = await _fatores.DefinirAsync(
                escopo.Value.OrganizacaoId,
                entrada.Fatores,
                _relogio.GetUtcNow(),
                cancellationToken);

            if (resultado.IsFailed)
            {
                await transacao.RollbackAsync(cancellationToken);
                return resultado;
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: escopo.Value.OrganizacaoId,
                    AtorUsuarioId: escopo.Value.AtorUsuarioId,
                    Acao: AcoesAuditadas.FatoresDePontosAtualizados,
                    Entidade: EntidadesAuditadas.FatorDePontos,
                    EntidadeId: escopo.Value.OrganizacaoId,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "tipoResiduoId,fator,vigenteDe,vigenteAte"),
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

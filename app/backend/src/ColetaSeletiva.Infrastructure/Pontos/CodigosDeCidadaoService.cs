using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

/// <summary>
/// Gera, regenera e resolve o código pessoal do cidadão. O código é opaco e não guarda
/// nem deriva de dado pessoal (RF-06; DT-47).
/// </summary>
internal sealed class CodigosDeCidadaoService : ICodigosDeCidadao
{
    private const int TentativasDeGeracao = 5;

    private readonly ColetaSeletivaDbContext _dbContext;

    public CodigosDeCidadaoService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<CodigoDoCidadaoResposta> ObterOuGerarAsync(
        Guid cidadaoId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        var ativo = await ObterAtivoAsync(cidadaoId, cancellationToken);
        if (ativo is not null)
        {
            return ativo;
        }

        for (var tentativa = 0; tentativa < TentativasDeGeracao; tentativa++)
        {
            var novo = CodigoDoCidadao.Criar(
                cidadaoId,
                GeradorDeCodigoDoCidadao.Gerar(),
                agora);

            if (await _dbContext.CodigosDeCidadao
                .AnyAsync(codigo => codigo.Codigo == novo.Codigo, cancellationToken))
            {
                continue;
            }

            _dbContext.CodigosDeCidadao.Add(novo);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
                return Mapear(novo);
            }
            catch (DbUpdateException)
            {
                // Outra requisição gerou o código primeiro: devolve o ativo vencedor ou
                // tenta outro código quando a colisão foi só do valor.
                _dbContext.Entry(novo).State = EntityState.Detached;

                var vencedor = await ObterAtivoAsync(cidadaoId, cancellationToken);
                if (vencedor is not null)
                {
                    return vencedor;
                }
            }
        }

        throw new InvalidOperationException(
            "Não foi possível gerar um código único para o cidadão.");
    }

    public async Task<Result<CodigoDoCidadaoResposta>> RegenerarAsync(
        Guid cidadaoId,
        DateTimeOffset agora,
        CancellationToken cancellationToken = default)
    {
        await using var transacao = await _dbContext.Database.BeginTransactionAsync(
            cancellationToken);

        try
        {
            var ativos = await _dbContext.CodigosDeCidadao
                .Where(codigo => codigo.CidadaoId == cidadaoId && codigo.Ativo)
                .ToListAsync(cancellationToken);

            foreach (var ativo in ativos)
            {
                ativo.Desativar();
            }

            var novo = CodigoDoCidadao.Criar(
                cidadaoId,
                GeradorDeCodigoDoCidadao.Gerar(),
                agora);

            _dbContext.CodigosDeCidadao.Add(novo);

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);

            return Result.Ok(Mapear(novo));
        }
        catch (DbUpdateException)
        {
            await transacao.RollbackAsync(cancellationToken);

            return Result.Fail<CodigoDoCidadaoResposta>(
                new ErroDeConflito(
                    CodigosDeErro.EstadoInvalido,
                    "Outro código foi gerado ao mesmo tempo. Tente novamente."));
        }
    }

    public async Task<Result<CodigoIdentificadoResposta>> IdentificarAsync(
        string codigo,
        CancellationToken cancellationToken = default)
    {
        var normalizado = GeradorDeCodigoDoCidadao.Normalizar(codigo);

        // Código malformado ou com dígito inválido não identifica ninguém (RF-06; DT-47).
        if (!GeradorDeCodigoDoCidadao.Verificar(normalizado))
        {
            return NaoIdentificado();
        }

        var cidadaoId = await _dbContext.CodigosDeCidadao
            .AsNoTracking()
            .Where(item => item.Codigo == normalizado && item.Ativo)
            .Select(item => (Guid?)item.CidadaoId)
            .FirstOrDefaultAsync(cancellationToken);

        if (cidadaoId is not Guid cidadao)
        {
            return NaoIdentificado();
        }

        return Result.Ok(new CodigoIdentificadoResposta(cidadao, normalizado));
    }

    private async Task<CodigoDoCidadaoResposta?> ObterAtivoAsync(
        Guid cidadaoId,
        CancellationToken cancellationToken)
    {
        var ativo = await _dbContext.CodigosDeCidadao
            .AsNoTracking()
            .Where(codigo => codigo.CidadaoId == cidadaoId && codigo.Ativo)
            .Select(codigo => new { codigo.Codigo, codigo.GeradoEmUtc })
            .FirstOrDefaultAsync(cancellationToken);

        return ativo is null
            ? null
            : new CodigoDoCidadaoResposta(ativo.Codigo, ativo.GeradoEmUtc);
    }

    private static Result<CodigoIdentificadoResposta> NaoIdentificado()
    {
        return Result.Fail<CodigoIdentificadoResposta>(
            new ErroNaoEncontrado("Código não encontrado ou inativo."));
    }

    private static CodigoDoCidadaoResposta Mapear(CodigoDoCidadao codigo)
    {
        return new CodigoDoCidadaoResposta(codigo.Codigo, codigo.GeradoEmUtc);
    }
}

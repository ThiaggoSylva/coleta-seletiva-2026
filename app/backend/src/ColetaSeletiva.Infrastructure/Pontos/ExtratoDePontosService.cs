using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Pontos;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class ExtratoDePontosService : IExtratoDePontos
{
    private readonly ColetaSeletivaDbContext _dbContext;

    public ExtratoDePontosService(ColetaSeletivaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ExtratoDePontosResposta> ObterAsync(
        Guid cidadaoId,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken = default)
    {
        var consulta = _dbContext
            .LancamentosDePontos
            .AsNoTracking()
            .Where(lancamento => lancamento.CidadaoId == cidadaoId);

        var total = await consulta.CountAsync(cancellationToken);

        var lancamentos = await consulta
            .OrderByDescending(lancamento => lancamento.OcorridoEmUtc)
            .ThenByDescending(lancamento => lancamento.Id)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        // Saldo e acumulado são derivados do livro-razão; pendência não entra em nenhum dos dois
        // (RN-02; DT-45).
        var saldo = await consulta
            .Where(lancamento => lancamento.Tipo != TipoLancamentoDePontos.Pendencia)
            .SumAsync(lancamento => (long?)lancamento.Pontos, cancellationToken) ?? 0L;

        var itens = await MontarItensAsync(lancamentos, cancellationToken);

        var faixas = await _dbContext
            .FaixasDeNivel
            .AsNoTracking()
            .OrderBy(faixa => faixa.PontosMinimos)
            .Select(faixa => new FaixaDeNivelDoCidadao(faixa.Nome, faixa.PontosMinimos))
            .ToListAsync(cancellationToken);

        var nivel = ConfiguracaoDeNiveis.DerivarNivel(faixas, saldo);
        var proxima = ConfiguracaoDeNiveis.DerivarProximaFaixa(faixas, saldo);

        return new ExtratoDePontosResposta(
            Itens: itens,
            Pagina: pagina,
            TamanhoPagina: tamanhoPagina,
            Total: total,
            Saldo: saldo,
            PontosAcumulados: saldo,
            Nivel: nivel,
            ProximoNivel: proxima,
            PontosParaProximoNivel: proxima is null
                ? null
                : (int)Math.Max(proxima.PontosMinimos - saldo, 0L));
    }

    public async Task<LancamentoDoExtratoResposta?> ObterLancamentoAsync(
        Guid cidadaoId,
        Guid lancamentoId,
        CancellationToken cancellationToken = default)
    {
        var lancamento = await _dbContext
            .LancamentosDePontos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == lancamentoId && item.CidadaoId == cidadaoId,
                cancellationToken);

        if (lancamento is null)
        {
            return null;
        }

        var itens = await MontarItensAsync([lancamento], cancellationToken);

        return itens.Single();
    }

    private async Task<IReadOnlyList<LancamentoDoExtratoResposta>> MontarItensAsync(
        IReadOnlyList<LancamentoDePontos> lancamentos,
        CancellationToken cancellationToken)
    {
        if (lancamentos.Count == 0)
        {
            return [];
        }

        var registroIds = lancamentos
            .Select(lancamento => lancamento.RegistroVolumeId)
            .Distinct()
            .ToList();

        // O cidadão não tem escopo de organização, então o filtro de tenant de RegistroDeVolume
        // é desconsiderado apenas para os registros dos próprios lançamentos já filtrados acima.
        var registros = await _dbContext
            .RegistrosDeVolume
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(registro => registroIds.Contains(registro.Id))
            .Select(registro => new
            {
                registro.Id,
                registro.TipoResiduoId,
                registro.Quantidade,
            })
            .ToListAsync(cancellationToken);

        var tipoIds = registros
            .Select(registro => registro.TipoResiduoId)
            .Distinct()
            .ToList();

        var tipos = await _dbContext
            .TiposResiduo
            .AsNoTracking()
            .Where(tipo => tipoIds.Contains(tipo.Id))
            .Select(tipo => new
            {
                tipo.Id,
                tipo.Codigo,
                tipo.Nome,
                tipo.Unidade,
            })
            .ToListAsync(cancellationToken);

        var registroPorId = registros.ToDictionary(registro => registro.Id);
        var tipoPorId = tipos.ToDictionary(
            tipo => tipo.Id,
            tipo => new TipoDoResiduoDoExtrato(
                tipo.Id,
                tipo.Codigo,
                tipo.Nome,
                tipo.Unidade.ToString()));

        return lancamentos
            .Select(lancamento =>
            {
                registroPorId.TryGetValue(lancamento.RegistroVolumeId, out var registro);

                TipoDoResiduoDoExtrato? tipo = registro is not null
                    && tipoPorId.TryGetValue(registro.TipoResiduoId, out var encontrado)
                        ? encontrado
                        : null;

                return new LancamentoDoExtratoResposta(
                    Id: lancamento.Id,
                    Tipo: lancamento.Tipo.ToString(),
                    Pontos: lancamento.Pontos,
                    Fator: lancamento.Fator,
                    OcorridoEmUtc: lancamento.OcorridoEmUtc,
                    Motivo: lancamento.Motivo,
                    OrganizacaoId: lancamento.OrganizacaoId,
                    RegistroVolumeId: lancamento.RegistroVolumeId,
                    Quantidade: registro?.Quantidade,
                    TipoResiduo: tipo);
            })
            .ToList();
    }
}

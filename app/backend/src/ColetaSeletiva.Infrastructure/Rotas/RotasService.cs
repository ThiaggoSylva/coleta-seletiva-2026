using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Rotas;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Identidade;
using ColetaSeletiva.Domain.Retiradas;
using ColetaSeletiva.Infrastructure.Identidade;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Rotas;

/// <summary>
/// Montagem, ordenação, atribuição e estados da rota, sempre restritos à
/// organização do token (RF-12; RF-13; RN-05; RN-06; DT-28).
/// </summary>
internal sealed class RotasService : IRotas
{
    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly UserManager<Usuario> _usuarios;
    private readonly TimeProvider _relogio;

    public RotasService(
        ColetaSeletivaDbContext dbContext,
        UserManager<Usuario> usuarios,
        TimeProvider relogio)
    {
        _dbContext = dbContext;
        _usuarios = usuarios;
        _relogio = relogio;
    }

    public async Task<IReadOnlyList<RotaResposta>> ListarAsync(
        Guid organizacaoId,
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default)
    {
        var consulta = _dbContext
            .Rotas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(rota => rota.Itens)
            .Where(rota => rota.OrganizacaoId == organizacaoId);

        if (filtro?.Data is DateOnly data)
        {
            consulta = consulta.Where(rota => rota.DataLocal == data);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.Periodo))
        {
            if (!Enum.TryParse<PeriodoDeRetirada>(
                    filtro.Periodo,
                    ignoreCase: true,
                    out var periodo))
            {
                return [];
            }

            consulta = consulta.Where(rota => rota.Periodo == periodo);
        }

        var rotas = await consulta
            .OrderBy(rota => rota.DataLocal)
            .ThenBy(rota => rota.Periodo)
            .ToListAsync(cancellationToken);

        return await MapearVariasAsync(rotas, cancellationToken);
    }

    public async Task<Result<RotaResposta>> ObterAsync(
        Guid organizacaoId,
        Guid rotaId,
        CancellationToken cancellationToken = default)
    {
        var rota = await CarregarAsync(organizacaoId, rotaId, cancellationToken);

        return rota is null
            ? Result.Fail<RotaResposta>(new ErroNaoEncontrado("Rota não encontrada."))
            : Result.Ok(await MapearAsync(rota, cancellationToken));
    }

    public async Task<IReadOnlyList<RotaResposta>> ListarDoColetorAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        FiltroDeRotas filtro,
        CancellationToken cancellationToken = default)
    {
        var consulta = _dbContext
            .Rotas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(rota => rota.Itens)
            .Where(rota => rota.OrganizacaoId == organizacaoId
                && rota.ColetorUsuarioId == coletorUsuarioId);

        if (filtro?.Data is DateOnly data)
        {
            consulta = consulta.Where(rota => rota.DataLocal == data);
        }

        if (!string.IsNullOrWhiteSpace(filtro?.Periodo))
        {
            if (!Enum.TryParse<PeriodoDeRetirada>(
                    filtro.Periodo,
                    ignoreCase: true,
                    out var periodo))
            {
                return [];
            }

            consulta = consulta.Where(rota => rota.Periodo == periodo);
        }

        var rotas = await consulta
            .OrderBy(rota => rota.DataLocal)
            .ThenBy(rota => rota.Periodo)
            .ToListAsync(cancellationToken);

        return await MapearVariasAsync(rotas, cancellationToken);
    }

    public async Task<Result<RotaResposta>> ObterDoColetorAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        Guid rotaId,
        CancellationToken cancellationToken = default)
    {
        var rota = await _dbContext
            .Rotas
            .IgnoreQueryFilters()
            .Include(candidata => candidata.Itens)
            .FirstOrDefaultAsync(
                candidata => candidata.Id == rotaId
                    && candidata.OrganizacaoId == organizacaoId
                    && candidata.ColetorUsuarioId == coletorUsuarioId,
                cancellationToken);

        return rota is null
            ? Result.Fail<RotaResposta>(new ErroNaoEncontrado("Rota não encontrada."))
            : Result.Ok(await MapearAsync(rota, cancellationToken));
    }

    public async Task<Result<RotaResposta>> MontarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        MontarRotaEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        if (!Enum.TryParse<PeriodoDeRetirada>(
                entrada.Periodo,
                ignoreCase: true,
                out var periodo)
            || !Enum.IsDefined(periodo))
        {
            return Result.Fail<RotaResposta>(
                new ErroDeValidacao("periodo", "Informe um período válido."));
        }

        var coordenadas = ValidarCoordenadas(entrada.Coordenadas);
        if (coordenadas.IsFailed)
        {
            return Result.Fail<RotaResposta>(coordenadas.Errors);
        }

        var jaExiste = await _dbContext
            .Rotas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                rota => rota.OrganizacaoId == organizacaoId
                    && rota.DataLocal == entrada.Data
                    && rota.Periodo == periodo
                    && rota.Estado != EstadoDaRota.Cancelada,
                cancellationToken);

        if (jaExiste)
        {
            return Result.Fail<RotaResposta>(
                new ErroDeConflito(
                    CodigosDeErro.RotaDuplicada,
                    "Já existe uma rota para essa data e período."));
        }

        var elegiveis = await _dbContext
            .SolicitacoesDeRetirada
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(solicitacao => solicitacao.OrganizacaoId == organizacaoId
                && solicitacao.DataLocal == entrada.Data
                && solicitacao.Periodo == periodo
                && solicitacao.Estado == EstadoSolicitacao.Agendada)
            .OrderBy(solicitacao => solicitacao.Id)
            .ToListAsync(cancellationToken);

        var ids = elegiveis.Select(solicitacao => solicitacao.Id).ToList();
        if (ids.Count > 0)
        {
            var emOutraRota = await (
                    from item in _dbContext.RotaItens.IgnoreQueryFilters().AsNoTracking()
                    join rota in _dbContext.Rotas.IgnoreQueryFilters().AsNoTracking()
                        on item.RotaId equals rota.Id
                    where item.Ativa
                        && ids.Contains(item.SolicitacaoDeRetiradaId)
                        && (rota.Estado == EstadoDaRota.Planejada
                            || rota.Estado == EstadoDaRota.EmAndamento)
                    select item.SolicitacaoDeRetiradaId)
                .AnyAsync(cancellationToken);

            if (emOutraRota)
            {
                return Result.Fail<RotaResposta>(
                    new ErroDeConflito(
                        CodigosDeErro.RetiradaJaEmRota,
                        "Uma das retiradas já pertence a outra rota ativa."));
            }
        }

        string? coletor = null;
        if (entrada.ColetorUsuarioId is Guid coletorUsuarioId)
        {
            var validacao = await ValidarColetorAsync(
                organizacaoId,
                coletorUsuarioId,
                cancellationToken);

            if (validacao is not null)
            {
                return Result.Fail<RotaResposta>(validacao);
            }

            coletor = coletorUsuarioId.ToString();
        }

        var agora = _relogio.GetUtcNow();
        var rotaNova = Rota.Criar(organizacaoId, entrada.Data, periodo, agora);

        var pontos = elegiveis
            .Select(solicitacao => coordenadas.Value.TryGetValue(
                solicitacao.Id,
                out var coordenada)
                ? new PontoDaRota(solicitacao.Id, coordenada.Latitude, coordenada.Longitude)
                : new PontoDaRota(solicitacao.Id, null, null))
            .ToList();

        foreach (var solicitacaoId in SugestaoDeOrdem.Sugerir(pontos))
        {
            rotaNova.AdicionarItem(solicitacaoId, OrigemDaOrdem.Sugerida, agora);
        }

        if (coletor is not null)
        {
            rotaNova.AtribuirColetor(Guid.Parse(coletor), agora);
        }

        _dbContext.Rotas.Add(rotaNova);

        Result salvo;
        try
        {
            salvo = await SalvarAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // O índice único filtrado garante no banco a retirada em uma única rota ativa.
            return Result.Fail<RotaResposta>(
                new ErroDeConflito(
                    CodigosDeErro.RetiradaJaEmRota,
                    "Uma das retiradas já pertence a outra rota ativa."));
        }

        if (salvo.IsFailed)
        {
            return Result.Fail<RotaResposta>(salvo.Errors);
        }

        return Result.Ok(await MapearAsync(rotaNova, cancellationToken));
    }

    public async Task<Result<RotaResposta>> ReordenarAsync(
        Guid organizacaoId,
        Guid rotaId,
        ReordenarRotaEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var rota = await CarregarAsync(organizacaoId, rotaId, cancellationToken);
        if (rota is null)
        {
            return Result.Fail<RotaResposta>(new ErroNaoEncontrado("Rota não encontrada."));
        }

        var versao = ConferirVersao(rota, entrada.Versao);
        if (versao is not null)
        {
            return Result.Fail<RotaResposta>(versao);
        }

        if (!rota.EstaAtiva)
        {
            return EstadoInvalido("Somente rotas Planejada ou Em andamento podem ser reordenadas.");
        }

        if (entrada.Itens is null || entrada.Itens.Count != rota.Itens.Count)
        {
            return Result.Fail<RotaResposta>(
                new ErroDeValidacao("itens", "Informe a ordem de todos os itens da rota."));
        }

        if (entrada.Itens
            .Select(item => item.SolicitacaoDeRetiradaId)
            .Distinct()
            .Count() != entrada.Itens.Count)
        {
            return Result.Fail<RotaResposta>(
                new ErroDeValidacao("itens", "Não repita retiradas na ordem."));
        }

        var idsDaRota = rota.Itens
            .Select(item => item.SolicitacaoDeRetiradaId)
            .ToList();

        if (entrada.Itens
            .Any(item => !idsDaRota.Contains(item.SolicitacaoDeRetiradaId)))
        {
            return Result.Fail<RotaResposta>(
                new ErroDeValidacao("itens", "A ordem deve referenciar apenas itens da rota."));
        }

        var ordens = entrada.Itens
            .Select(item => item.Ordem)
            .OrderBy(ordem => ordem)
            .ToList();

        if (ordens.Where((ordem, indice) => ordem != indice + 1).Any())
        {
            return Result.Fail<RotaResposta>(
                new ErroDeValidacao(
                    "itens",
                    "As ordens devem ser únicas e contínuas, de 1 até a quantidade de itens."));
        }

        var agora = _relogio.GetUtcNow();

        // O índice único (RotaId, Ordem) não aceita trocas diretas: afastamos as
        // ordens atuais e só então aplicamos a ordem informada (RF-12; DT-28).
        rota.PrepararReordenacao(agora);

        var afastamento = await SalvarAsync(cancellationToken);
        if (afastamento.IsFailed)
        {
            return Result.Fail<RotaResposta>(afastamento.Errors);
        }

        rota.DefinirOrdem(
            entrada.Itens
                .Select(item => (item.SolicitacaoDeRetiradaId, item.Ordem))
                .ToList(),
            OrigemDaOrdem.Manual,
            agora);

        var salvo = await SalvarAsync(cancellationToken);
        if (salvo.IsFailed)
        {
            return Result.Fail<RotaResposta>(salvo.Errors);
        }

        return Result.Ok(await MapearAsync(rota, cancellationToken));
    }

    public async Task<Result<RotaResposta>> AtribuirColetorAsync(
        Guid organizacaoId,
        Guid rotaId,
        AtribuirColetorEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var rota = await CarregarAsync(organizacaoId, rotaId, cancellationToken);
        if (rota is null)
        {
            return Result.Fail<RotaResposta>(new ErroNaoEncontrado("Rota não encontrada."));
        }

        var versao = ConferirVersao(rota, entrada.Versao);
        if (versao is not null)
        {
            return Result.Fail<RotaResposta>(versao);
        }

        if (!rota.EstaAtiva)
        {
            return EstadoInvalido("Somente rotas Planejada ou Em andamento recebem coletor.");
        }

        var validacao = await ValidarColetorAsync(
            organizacaoId,
            entrada.ColetorUsuarioId,
            cancellationToken);

        if (validacao is not null)
        {
            return Result.Fail<RotaResposta>(validacao);
        }

        rota.AtribuirColetor(entrada.ColetorUsuarioId, _relogio.GetUtcNow());

        var salvo = await SalvarAsync(cancellationToken);
        if (salvo.IsFailed)
        {
            return Result.Fail<RotaResposta>(salvo.Errors);
        }

        return Result.Ok(await MapearAsync(rota, cancellationToken));
    }

    public async Task<Result<RotaResposta>> TransicionarAsync(
        Guid organizacaoId,
        Guid rotaId,
        string acao,
        TransicionarRotaEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var rota = await CarregarAsync(organizacaoId, rotaId, cancellationToken);
        if (rota is null)
        {
            return Result.Fail<RotaResposta>(new ErroNaoEncontrado("Rota não encontrada."));
        }

        var versao = ConferirVersao(rota, entrada.Versao);
        if (versao is not null)
        {
            return Result.Fail<RotaResposta>(versao);
        }

        var agora = _relogio.GetUtcNow();

        try
        {
            switch (acao?.ToLowerInvariant())
            {
                case "iniciar":
                    rota.Iniciar(agora);
                    break;
                case "concluir":
                    rota.Concluir(agora);
                    break;
                case "cancelar":
                    rota.Cancelar(agora);
                    break;
                default:
                    return Result.Fail<RotaResposta>(
                        new ErroDeValidacao(
                            "acao",
                            "Informe iniciar, concluir ou cancelar."));
            }
        }
        catch (InvalidOperationException excecao)
        {
            return EstadoInvalido(excecao.Message);
        }

        var salvo = await SalvarAsync(cancellationToken);
        if (salvo.IsFailed)
        {
            return Result.Fail<RotaResposta>(salvo.Errors);
        }

        return Result.Ok(await MapearAsync(rota, cancellationToken));
    }

    private async Task<Rota?> CarregarAsync(
        Guid organizacaoId,
        Guid rotaId,
        CancellationToken cancellationToken)
    {
        return await _dbContext
            .Rotas
            .IgnoreQueryFilters()
            .Include(rota => rota.Itens)
            .FirstOrDefaultAsync(
                rota => rota.Id == rotaId && rota.OrganizacaoId == organizacaoId,
                cancellationToken);
    }

    private async Task<Result> SalvarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail(VersaoDesatualizada());
        }
    }

    private static Result<Dictionary<Guid, (double Latitude, double Longitude)>>
        ValidarCoordenadas(IReadOnlyList<CoordenadaDeRetiradaEntrada>? coordenadas)
    {
        var mapa = new Dictionary<Guid, (double Latitude, double Longitude)>();

        if (coordenadas is null)
        {
            return Result.Ok(mapa);
        }

        foreach (var coordenada in coordenadas)
        {
            if (coordenada.SolicitacaoDeRetiradaId == Guid.Empty
                || coordenada.Latitude is < -90 or > 90
                || coordenada.Longitude is < -180 or > 180)
            {
                return Result.Fail<
                    Dictionary<Guid, (double Latitude, double Longitude)>>(
                    new ErroDeValidacao(
                        "coordenadas",
                        "Informe retirada e coordenadas válidas."));
            }

            if (!mapa.TryAdd(
                    coordenada.SolicitacaoDeRetiradaId,
                    (coordenada.Latitude, coordenada.Longitude)))
            {
                return Result.Fail<
                    Dictionary<Guid, (double Latitude, double Longitude)>>(
                    new ErroDeValidacao(
                        "coordenadas",
                        "Não repita a mesma retirada nas coordenadas."));
            }
        }

        return Result.Ok(mapa);
    }

    private async Task<ErroDeValidacao?> ValidarColetorAsync(
        Guid organizacaoId,
        Guid coletorUsuarioId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (coletorUsuarioId == Guid.Empty)
        {
            return new ErroDeValidacao("coletorUsuarioId", "Informe o coletor.");
        }

        var coletor = await _usuarios.FindByIdAsync(coletorUsuarioId.ToString());
        if (coletor is null
            || coletor.OrganizacaoId != organizacaoId
            || !coletor.Ativo)
        {
            return new ErroDeValidacao(
                "coletorUsuarioId",
                "Informe um coletor ativo da organização.");
        }

        var papeis = await _usuarios.GetRolesAsync(coletor);

        return papeis.Count == 1 && papeis[0] == Papeis.Coletor
            ? null
            : new ErroDeValidacao(
                "coletorUsuarioId",
                "A conta informada não é de coletor.");
    }

    private static ErroDeConflito? ConferirVersao(Rota rota, string versao)
    {
        if (string.IsNullOrWhiteSpace(versao))
        {
            return VersaoDesatualizada();
        }

        byte[] informada;
        try
        {
            informada = Convert.FromBase64String(versao);
        }
        catch (FormatException)
        {
            return VersaoDesatualizada();
        }

        return informada.AsSpan().SequenceEqual(rota.Versao)
            ? null
            : VersaoDesatualizada();
    }

    private static ErroDeConflito VersaoDesatualizada() =>
        new(
            CodigosDeErro.VersaoDesatualizada,
            "A rota foi alterada por outra pessoa. Atualize e tente novamente.");

    private static Result<RotaResposta> EstadoInvalido(string mensagem) =>
        Result.Fail<RotaResposta>(
            new ErroDeConflito(CodigosDeErro.EstadoInvalido, mensagem));

    private async Task<List<RotaResposta>> MapearVariasAsync(
        IReadOnlyList<Rota> rotas,
        CancellationToken cancellationToken)
    {
        var resposta = new List<RotaResposta>(rotas.Count);

        foreach (var rota in rotas)
        {
            resposta.Add(await MapearAsync(rota, cancellationToken));
        }

        return resposta;
    }

    private async Task<RotaResposta> MapearAsync(
        Rota rota,
        CancellationToken cancellationToken)
    {
        var ids = rota.Itens
            .Select(item => item.SolicitacaoDeRetiradaId)
            .ToList();

        Dictionary<Guid, SolicitacaoDeRetirada> solicitacoes = ids.Count == 0
            ? []
            : await _dbContext
                .SolicitacoesDeRetirada
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(solicitacao => ids.Contains(solicitacao.Id))
                .ToDictionaryAsync(
                    solicitacao => solicitacao.Id,
                    cancellationToken);

        var itens = rota.Itens
            .OrderBy(item => item.Ordem)
            .Select(item =>
            {
                var solicitacao = solicitacoes.GetValueOrDefault(item.SolicitacaoDeRetiradaId);

                return new ItemDaRotaResposta(
                    item.SolicitacaoDeRetiradaId,
                    item.Ordem,
                    item.OrigemDaOrdem.ToString(),
                    item.Ativa,
                    solicitacao?.NomeCidadao,
                    solicitacao?.TelefoneCidadao,
                    solicitacao?.MunicipioNome ?? string.Empty,
                    solicitacao?.Bairro ?? string.Empty,
                    solicitacao?.Rua ?? string.Empty,
                    solicitacao?.Numero ?? string.Empty);
            })
            .ToList();

        return new RotaResposta(
            rota.Id,
            rota.DataLocal,
            rota.Periodo.ToString(),
            rota.ColetorUsuarioId,
            rota.Estado.ToString(),
            Convert.ToBase64String(rota.Versao),
            rota.CriadoEmUtc,
            rota.AtualizadoEmUtc,
            itens);
    }
}

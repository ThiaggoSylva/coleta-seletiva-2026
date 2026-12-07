using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Fotos;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Domain.Fotos;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;

namespace ColetaSeletiva.Infrastructure.Fotos;

/// <summary>
/// Upload, decisão e serving público das fotos dos pontos (RF-09, RF-10; DT-48; DT-49).
/// A decisão grava auditoria no mesmo <c>SaveChanges</c> da mudança de estado, e a foto
/// só é servida quando está Aprovada, o ponto está ativo e a organização está publicada.
/// </summary>
internal sealed class FotosDePontosService : IFotosDePontos
{
    private const int TamanhoDoBlocoDeLeitura = 81920;

    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly IValidadorDeImagem _validador;
    private readonly IArmazenamentoDeFotos _armazenamento;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly OpcoesDeFotos _opcoes;
    private readonly TimeProvider _relogio;

    public FotosDePontosService(
        ColetaSeletivaDbContext dbContext,
        IValidadorDeImagem validador,
        IArmazenamentoDeFotos armazenamento,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        OpcoesDeFotos opcoes,
        TimeProvider relogio)
    {
        _dbContext = dbContext;
        _validador = validador;
        _armazenamento = armazenamento;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _opcoes = opcoes;
        _relogio = relogio;
    }

    public async Task<Result<IReadOnlyList<FotoDePontoResposta>>> ListarAsync(
        Guid organizacaoId,
        Guid pontoId,
        CancellationToken cancellationToken = default)
    {
        if (!await PontoPertenceAOrganizacaoAsync(organizacaoId, pontoId, cancellationToken))
        {
            return Result.Fail<IReadOnlyList<FotoDePontoResposta>>(PontoNaoEncontrado());
        }

        var fotos = await _dbContext
            .FotosDePontos
            .AsNoTracking()
            .Where(foto => foto.OrganizacaoId == organizacaoId
                && foto.PontoColetaId == pontoId)
            .OrderByDescending(foto => foto.CriadoEmUtc)
            .ThenBy(foto => foto.Id)
            .ToListAsync(cancellationToken);

        return Result.Ok<IReadOnlyList<FotoDePontoResposta>>(
            fotos.Select(ConversaoDeFoto.ParaResposta).ToList());
    }

    public async Task<Result<FotoDePontoResposta>> EnviarAsync(
        Guid organizacaoId,
        Guid autorUsuarioId,
        Guid pontoId,
        UploadDeFoto arquivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(arquivo);

        if (correlacaoId == Guid.Empty)
        {
            throw new ArgumentException(
                "A correlação da operação não pode ser vazia.",
                nameof(correlacaoId));
        }

        if (!await PontoPertenceAOrganizacaoAsync(organizacaoId, pontoId, cancellationToken))
        {
            return Result.Fail<FotoDePontoResposta>(PontoNaoEncontrado());
        }

        if (arquivo.TamanhoBytes > _opcoes.TamanhoMaximoEmBytes)
        {
            return Result.Fail<FotoDePontoResposta>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter no máximo {_opcoes.TamanhoMaximoEmBytes} bytes."));
        }

        var conteudo = await LerComLimiteAsync(
            arquivo.Conteudo,
            _opcoes.TamanhoMaximoEmBytes,
            cancellationToken);

        if (conteudo is null)
        {
            return Result.Fail<FotoDePontoResposta>(
                new ErroDeArquivoRecusado(
                    $"A foto deve ter no máximo {_opcoes.TamanhoMaximoEmBytes} bytes."));
        }

        var imagem = _validador.Validar(conteudo, _opcoes);
        if (imagem.IsFailed)
        {
            return Result.Fail<FotoDePontoResposta>(imagem.Errors);
        }

        var ativas = await _dbContext
            .FotosDePontos
            .CountAsync(
                foto => foto.PontoColetaId == pontoId
                    && (foto.Estado == EstadoDaFoto.Pendente
                        || foto.Estado == EstadoDaFoto.Aprovada),
                cancellationToken);

        if (ativas >= _opcoes.QuantidadeMaximaPorPonto)
        {
            return Result.Fail<FotoDePontoResposta>(
                new ErroDeConflito(
                    CodigosDeErro.LimiteDeFotos,
                    $"O ponto já possui o número máximo de {_opcoes.QuantidadeMaximaPorPonto} fotos."));
        }

        var normalizada = imagem.Value;
        var duplicada = await _dbContext
            .FotosDePontos
            .AnyAsync(
                foto => foto.PontoColetaId == pontoId
                    && foto.Hash == normalizada.Hash
                    && foto.Estado != EstadoDaFoto.Removida,
                cancellationToken);

        if (duplicada)
        {
            return Result.Fail<FotoDePontoResposta>(
                new ErroDeConflito(
                    CodigosDeErro.FotoDuplicada,
                    "Esta imagem já foi enviada para o ponto."));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        string? nomeDoArquivo = null;

        try
        {
            nomeDoArquivo = await _armazenamento.SalvarAsync(
                normalizada.Conteudo,
                normalizada.Extensao,
                cancellationToken);

            var foto = FotoDePonto.CriarPendente(
                organizacaoId,
                pontoId,
                nomeDoArquivo,
                normalizada.TipoConteudo,
                normalizada.Conteudo.Length,
                normalizada.Largura,
                normalizada.Altura,
                normalizada.Hash,
                autorUsuarioId,
                _relogio.GetUtcNow());

            _dbContext.FotosDePontos.Add(foto);
            RegistrarAuditoria(
                foto,
                AcoesAuditadas.FotoDePontoEnviada,
                autorUsuarioId,
                correlacaoId,
                $"estado={foto.Estado};tipo={foto.TipoConteudo};bytes={foto.TamanhoBytes}");

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);

            return Result.Ok(ConversaoDeFoto.ParaResposta(foto));
        }
        catch
        {
            await transacao.RollbackAsync(CancellationToken.None);

            if (nomeDoArquivo is not null)
            {
                await TentarRemoverArquivoAsync(nomeDoArquivo);
            }

            throw;
        }
    }

    public async Task<Result<FotoDePontoResposta>> AprovarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var foto = await ObterParaDecisaoAsync(
            organizacaoId,
            pontoId,
            fotoId,
            cancellationToken);

        if (foto is null)
        {
            return Result.Fail<FotoDePontoResposta>(FotoNaoEncontrada());
        }

        try
        {
            foto.Aprovar(atorUsuarioId, _relogio.GetUtcNow());
        }
        catch (InvalidOperationException)
        {
            return Result.Fail<FotoDePontoResposta>(EstadoInvalido());
        }

        RegistrarAuditoria(
            foto,
            AcoesAuditadas.FotoDePontoAprovada,
            atorUsuarioId,
            correlacaoId,
            $"estado={foto.Estado}");

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(ConversaoDeFoto.ParaResposta(foto));
    }

    public async Task<Result<FotoDePontoResposta>> RejeitarAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var foto = await ObterParaDecisaoAsync(
            organizacaoId,
            pontoId,
            fotoId,
            cancellationToken);

        if (foto is null)
        {
            return Result.Fail<FotoDePontoResposta>(FotoNaoEncontrada());
        }

        try
        {
            foto.Rejeitar(motivo, atorUsuarioId, _relogio.GetUtcNow());
        }
        catch (InvalidOperationException)
        {
            return Result.Fail<FotoDePontoResposta>(EstadoInvalido());
        }

        RegistrarAuditoria(
            foto,
            AcoesAuditadas.FotoDePontoRejeitada,
            atorUsuarioId,
            correlacaoId,
            $"estado={foto.Estado};motivo={foto.Motivo}");

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(ConversaoDeFoto.ParaResposta(foto));
    }

    public async Task<Result<FotoDePontoResposta>> RemoverAsync(
        Guid organizacaoId,
        Guid atorUsuarioId,
        Guid pontoId,
        Guid fotoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        var foto = await ObterParaDecisaoAsync(
            organizacaoId,
            pontoId,
            fotoId,
            cancellationToken);

        if (foto is null)
        {
            return Result.Fail<FotoDePontoResposta>(FotoNaoEncontrada());
        }

        try
        {
            foto.Remover(motivo, atorUsuarioId, _relogio.GetUtcNow());
        }
        catch (InvalidOperationException)
        {
            return Result.Fail<FotoDePontoResposta>(EstadoInvalido());
        }

        RegistrarAuditoria(
            foto,
            AcoesAuditadas.FotoDePontoRemovida,
            atorUsuarioId,
            correlacaoId,
            $"estado={foto.Estado};motivo={foto.Motivo}");

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Result.Ok(ConversaoDeFoto.ParaResposta(foto));
    }

    public async Task<Result<IReadOnlyList<FotoDePontoResposta>>> ListarPublicasAsync(
        Guid pontoId,
        CancellationToken cancellationToken = default)
    {
        var ponto = await (
                from p in _dbContext.PontosDeColeta
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                join o in _dbContext.Organizacoes
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    on p.OrganizacaoId equals o.Id
                where p.Id == pontoId
                    && p.ExcluidoEmUtc == null
                    && p.Status == StatusPonto.Ativo
                    && o.Publicada
                select p)
            .FirstOrDefaultAsync(cancellationToken);

        if (ponto is null)
        {
            return Result.Fail<IReadOnlyList<FotoDePontoResposta>>(PontoNaoEncontrado());
        }

        var fotos = await _dbContext
            .FotosDePontos
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(foto => foto.PontoColetaId == pontoId
                && foto.Estado == EstadoDaFoto.Aprovada)
            .OrderByDescending(foto => foto.DecididoEmUtc ?? foto.CriadoEmUtc)
            .ThenBy(foto => foto.Id)
            .ToListAsync(cancellationToken);

        return Result.Ok<IReadOnlyList<FotoDePontoResposta>>(
            fotos.Select(ConversaoDeFoto.ParaResposta).ToList());
    }

    public async Task<Result<ConteudoDaFoto>> ObterPublicaAsync(
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken = default)
    {
        var foto = await (
                from item in _dbContext.FotosDePontos
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                join ponto in _dbContext.PontosDeColeta
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    on item.PontoColetaId equals ponto.Id
                join organizacao in _dbContext.Organizacoes
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    on item.OrganizacaoId equals organizacao.Id
                where item.Id == fotoId
                    && item.PontoColetaId == pontoId
                    && item.Estado == EstadoDaFoto.Aprovada
                    && ponto.ExcluidoEmUtc == null
                    && ponto.Status == StatusPonto.Ativo
                    && organizacao.Publicada
                select item)
            .FirstOrDefaultAsync(cancellationToken);

        if (foto is null)
        {
            return Result.Fail<ConteudoDaFoto>(FotoNaoEncontrada());
        }

        var conteudo = await _armazenamento.AbrirAsync(foto.NomeDoArquivo, cancellationToken);
        if (conteudo is null)
        {
            return Result.Fail<ConteudoDaFoto>(FotoNaoEncontrada());
        }

        return Result.Ok(new ConteudoDaFoto(conteudo, foto.TipoConteudo));
    }

    private async Task<bool> PontoPertenceAOrganizacaoAsync(
        Guid organizacaoId,
        Guid pontoId,
        CancellationToken cancellationToken)
    {
        return await _dbContext
            .PontosDeColeta
            .AsNoTracking()
            .AnyAsync(
                ponto => ponto.Id == pontoId
                    && ponto.OrganizacaoId == organizacaoId
                    && ponto.ExcluidoEmUtc == null,
                cancellationToken);
    }

    private async Task<FotoDePonto?> ObterParaDecisaoAsync(
        Guid organizacaoId,
        Guid pontoId,
        Guid fotoId,
        CancellationToken cancellationToken)
    {
        return await _dbContext
            .FotosDePontos
            .FirstOrDefaultAsync(
                foto => foto.Id == fotoId
                    && foto.PontoColetaId == pontoId
                    && foto.OrganizacaoId == organizacaoId,
                cancellationToken);
    }

    /// <summary>
    /// Lê o upload em memória respeitando o limite configurado; ultrapassar o limite
    /// retorna <c>null</c> e nenhum arquivo é gravado (RF-09; DT-48).
    /// </summary>
    private static async Task<byte[]?> LerComLimiteAsync(
        Stream conteudo,
        long limite,
        CancellationToken cancellationToken)
    {
        using var memoria = new MemoryStream();
        var bloco = new byte[TamanhoDoBlocoDeLeitura];
        int lidos;

        while ((lidos = await conteudo.ReadAsync(bloco, cancellationToken)) > 0)
        {
            if (memoria.Length + lidos > limite)
            {
                return null;
            }

            memoria.Write(bloco, 0, lidos);
        }

        return memoria.ToArray();
    }

    private void RegistrarAuditoria(
        FotoDePonto foto,
        string acao,
        Guid atorUsuarioId,
        Guid correlacaoId,
        string camposAlterados)
    {
        _dbContext.Auditorias.Add(new Auditoria
        {
            OrganizacaoId = foto.OrganizacaoId,
            AtorUsuarioId = atorUsuarioId,
            Acao = acao,
            Entidade = EntidadesAuditadas.FotoPonto,
            EntidadeId = foto.Id,
            CorrelacaoId = correlacaoId,
            OcorridoEmUtc = _relogio.GetUtcNow(),
            CamposAlterados = camposAlterados,
        });
    }

    private async Task TentarRemoverArquivoAsync(string nomeDoArquivo)
    {
        try
        {
            await _armazenamento.RemoverAsync(nomeDoArquivo, CancellationToken.None);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static ErroNaoEncontrado PontoNaoEncontrado()
    {
        return new ErroNaoEncontrado("Ponto de coleta não encontrado.");
    }

    private static ErroNaoEncontrado FotoNaoEncontrada()
    {
        return new ErroNaoEncontrado("Foto não encontrada.");
    }

    private static ErroDeConflito EstadoInvalido()
    {
        return new ErroDeConflito(
            CodigosDeErro.EstadoInvalido,
            "A foto não está no estado necessário para esta operação.");
    }
}

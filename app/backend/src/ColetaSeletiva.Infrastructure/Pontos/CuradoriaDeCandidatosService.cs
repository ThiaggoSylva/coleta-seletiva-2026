using ColetaSeletiva.Application.Auditoria;
using ColetaSeletiva.Application.Erros;
using ColetaSeletiva.Application.Persistencia;
using ColetaSeletiva.Application.Pontos;
using ColetaSeletiva.Domain.Entidades;
using ColetaSeletiva.Infrastructure.Persistencia;
using FluentResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.Text;

namespace ColetaSeletiva.Infrastructure.Pontos;

internal sealed class CuradoriaDeCandidatosService : ICuradoriaDeCandidatos
{
    private const string IndiceDeNomeUnico = "UX_PontoColeta_OrganizacaoId_Nome";

    private readonly ColetaSeletivaDbContext _dbContext;
    private readonly TimeProvider _relogio;
    private readonly IRegistroDeAuditoria _auditoria;
    private readonly IUnidadeDeTrabalho _unidadeDeTrabalho;
    private readonly IPontosDeColeta _pontos;

    public CuradoriaDeCandidatosService(
        ColetaSeletivaDbContext dbContext,
        TimeProvider relogio,
        IRegistroDeAuditoria auditoria,
        IUnidadeDeTrabalho unidadeDeTrabalho,
        IPontosDeColeta pontos)
    {
        _dbContext = dbContext;
        _relogio = relogio;
        _auditoria = auditoria;
        _unidadeDeTrabalho = unidadeDeTrabalho;
        _pontos = pontos;
    }

    public async Task<Result<PontoDetalhe>> AprovarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        Guid candidatoId,
        AprovarCandidatoEntrada entrada,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var candidato = await _dbContext.PontosImportados
            .FirstOrDefaultAsync(
                c => c.Id == candidatoId && c.OrganizacaoId == organizacaoId,
                cancellationToken);

        if (candidato is null)
        {
            return Result.Fail<PontoDetalhe>(new ErroNaoEncontrado("Candidato não encontrado."));
        }

        if (candidato.Situacao != SituacaoCandidato.Pendente)
        {
            return Result.Fail<PontoDetalhe>(
                new ErroDeConflito(
                    CodigosDeErro.EstadoInvalido,
                    "Somente candidato Pendente pode ser aprovado."));
        }

        if (candidato.PendenciaDeTipo)
        {
            return Result.Fail<PontoDetalhe>(
                new ErroDeValidacao("tipos", "Candidato com pendência de tipo não pode ser aprovado."));
        }

        if (candidato.DuplicadoDeId is Guid duplicadoId)
        {
            // Verifica se a duplicata ainda está ativa.
            var candidatoOriginal = await _dbContext.PontosImportados
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == duplicadoId, cancellationToken);

            var pontoOriginal = candidatoOriginal is null
                ? await _dbContext.PontosDeColeta
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == duplicadoId && p.ExcluidoEmUtc == null, cancellationToken)
                : null;

            var duplicataAtiva = (candidatoOriginal is not null && candidatoOriginal.Situacao == SituacaoCandidato.Pendente)
                || (pontoOriginal is not null);

            if (duplicataAtiva)
            {
                return Result.Fail<PontoDetalhe>(
                    new ErroDeConflito(
                        CodigosDeErro.EstadoInvalido,
                        "Candidato duplicado não pode ser aprovado enquanto o original estiver ativo."));
            }

            // Libera a duplicata: o original foi rejeitado/excluído.
            var candidatoEditavel = await _dbContext.PontosImportados
                .FirstOrDefaultAsync(c => c.Id == candidato.Id, cancellationToken);
            candidatoEditavel?.LiberarDuplicata();
            if (candidatoEditavel is not null)
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        // Resolve município atendido.
        var municipioId = entrada.MunicipioId ?? 0;
        if (municipioId <= 0)
        {
            return Result.Fail<PontoDetalhe>(
                new ErroDeValidacao("municipioId", "Informe o município do ponto."));
        }

        var municipio = await (
                from vinculo in _dbContext.OrganizacaoMunicipios.AsNoTracking()
                join m in _dbContext.Municipios.AsNoTracking()
                    on vinculo.MunicipioId equals m.Id
                where vinculo.OrganizacaoId == organizacaoId
                    && vinculo.MunicipioId == municipioId
                select m)
            .FirstOrDefaultAsync(cancellationToken);

        if (municipio is null)
        {
            return Result.Fail<PontoDetalhe>(
                new ErroDeValidacao(
                    "municipioId",
                    "O município do ponto deve constar entre os municípios atendidos."));
        }

        // Resolve tipos.
        var tiposResiduoIds = entrada.TiposResiduoIds;
        if (tiposResiduoIds is null || tiposResiduoIds.Count == 0)
        {
            var habilitados = await _dbContext.OrganizacaoTipos
                .AsNoTracking()
                .Where(v => v.OrganizacaoId == organizacaoId)
                .Select(v => v.TipoResiduoId)
                .ToListAsync(cancellationToken);

            var mapaPorCodigo = await _dbContext.TiposResiduo
                .AsNoTracking()
                .ToDictionaryAsync(t => t.Codigo, t => t.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

            var resolvidos = new List<Guid>();
            var codigos = (candidato.TiposLidos ?? string.Empty)
                .Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var codigo in codigos)
            {
                if (mapaPorCodigo.TryGetValue(codigo, out var id) && habilitados.Contains(id))
                {
                    resolvidos.Add(id);
                }
            }

            if (resolvidos.Count == 0)
            {
                return Result.Fail<PontoDetalhe>(
                    new ErroDeValidacao("tipos", "Informe ao menos um tipo habilitado para o ponto."));
            }

            tiposResiduoIds = resolvidos.Distinct().ToList();
        }
        else
        {
            var habilitados = await _dbContext.OrganizacaoTipos
                .AsNoTracking()
                .Where(v => v.OrganizacaoId == organizacaoId)
                .Select(v => v.TipoResiduoId)
                .ToListAsync(cancellationToken);

            if (tiposResiduoIds.Except(habilitados).Any())
            {
                return Result.Fail<PontoDetalhe>(
                    new ErroDeValidacao(
                        "tiposResiduoIds",
                        "Todos os tipos aceitos devem estar habilitados pela organização."));
            }
        }

        var nome = string.IsNullOrWhiteSpace(entrada.Nome) ? candidato.Nome : entrada.Nome!.Trim();
        var bairro = string.IsNullOrWhiteSpace(entrada.Bairro) ? "A definir" : entrada.Bairro!.Trim();
        var rua = string.IsNullOrWhiteSpace(entrada.Rua)
            ? (string.IsNullOrWhiteSpace(candidato.Endereco) ? "A definir" : candidato.Endereco!.Trim())
            : entrada.Rua!.Trim();
        var numero = string.IsNullOrWhiteSpace(entrada.Numero) ? "s/n" : entrada.Numero!.Trim();
        var cep = string.IsNullOrWhiteSpace(entrada.Cep) ? "00000000" : entrada.Cep!.Trim();
        var complemento = entrada.Complemento;
        var observacoes = entrada.Observacoes ?? candidato.TiposLidos;
        var latitude = entrada.Latitude ?? candidato.Latitude;
        var longitude = entrada.Longitude ?? candidato.Longitude;
        var statusTexto = string.IsNullOrWhiteSpace(entrada.Status) ? "Ativo" : entrada.Status!;
        var status = ConversaoDePonto.ConverterStatus(statusTexto);

        var horarios = entrada.Horarios;
        if (horarios is null || horarios.Count == 0)
        {
            // Tenta um horário padrão.
            horarios = new List<HorarioDoPontoEntrada>
            {
                new("Monday", "08:00", "17:00"),
            };
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);

        try
        {
            var origemTipo = candidato.Fonte == FonteImportacao.FontePublica
                ? OrigemTipo.FontePublica
                : OrigemTipo.Planilha;

            var ponto = PontoDeColeta.Criar(
                nome: nome,
                municipioId: municipioId,
                uf: municipio.Uf,
                bairro: bairro,
                rua: rua,
                numero: numero,
                complemento: complemento,
                cep: cep,
                latitude: latitude,
                longitude: longitude,
                observacoes: observacoes,
                status: status,
                horarios: horarios.Select(ConversaoDePonto.ConverterHorario).ToList(),
                tiposResiduoIds: tiposResiduoIds,
                agora: _relogio.GetUtcNow(),
                origemTipo: origemTipo,
                loteImportacaoId: candidato.LoteImportacaoId);

            ((IEntidadeDaOrganizacao)ponto).OrganizacaoId = organizacaoId;

            _dbContext.PontosDeColeta.Add(ponto);

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException excecao) when (EhNomeDuplicado(excecao))
            {
                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail<PontoDetalhe>(
                    new ErroDeConflito(CodigosDeErro.NomeEmUso, "Já existe um ponto com este nome na organização."));
            }

            candidato.MarcarAprovado(ponto.Id, _relogio.GetUtcNow());

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Outra aprovação concorrente já marcou o candidato (RN-14; DT-43).
                await transacao.RollbackAsync(cancellationToken);
                return Result.Fail<PontoDetalhe>(
                    new ErroDeConflito(
                        CodigosDeErro.EstadoInvalido,
                        "O candidato foi aprovado por outra requisição. Atualize a fila."));
            }

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: organizacaoId,
                    AtorUsuarioId: atorUsuarioId,
                    Acao: AcoesAuditadas.CandidatoAprovado,
                    Entidade: EntidadesAuditadas.PontoImportado,
                    EntidadeId: candidato.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "aprovado"),
                cancellationToken);

            await transacao.CommitAsync(cancellationToken);

            return await _pontos.ObterAsync(organizacaoId, ponto.Id, cancellationToken);
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<Result<CandidatoCorrigidoResposta>> CorrigirAsync(
        Guid organizacaoId,
        Guid candidatoId,
        CorrigirCandidatoEntrada entrada,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entrada);

        var candidato = await _dbContext.PontosImportados
            .FirstOrDefaultAsync(
                c => c.Id == candidatoId && c.OrganizacaoId == organizacaoId,
                cancellationToken);

        if (candidato is null)
        {
            return Result.Fail<CandidatoCorrigidoResposta>(new ErroNaoEncontrado("Candidato não encontrado."));
        }

        if (candidato.Situacao != SituacaoCandidato.Pendente)
        {
            return Result.Fail<CandidatoCorrigidoResposta>(
                new ErroDeConflito(CodigosDeErro.EstadoInvalido, "Somente candidato Pendente pode ser corrigido."));
        }

        var nome = string.IsNullOrWhiteSpace(entrada.Nome) ? candidato.Nome : entrada.Nome!.Trim();
        var endereco = entrada.Endereco ?? candidato.Endereco;
        var latitude = entrada.Latitude ?? candidato.Latitude;
        var longitude = entrada.Longitude ?? candidato.Longitude;

        string? tiposLidos = candidato.TiposLidos;
        if (entrada.Tipos is not null)
        {
            tiposLidos = string.Join(";", entrada.Tipos);
        }

        var horariosLidos = entrada.HorariosLidos ?? candidato.HorariosLidos;

        // Recalcula pendência de tipo.
        var pendenciaDeTipo = candidato.PendenciaDeTipo;
        if (entrada.Tipos is not null && entrada.Tipos.Count > 0)
        {
            var habilitados = await _dbContext.OrganizacaoTipos
                .AsNoTracking()
                .Where(v => v.OrganizacaoId == organizacaoId)
                .Join(_dbContext.TiposResiduo.AsNoTracking(), v => v.TipoResiduoId, t => t.Id, (v, t) => t)
                .ToListAsync(cancellationToken);

            pendenciaDeTipo = entrada.Tipos.Any(t =>
                !habilitados.Any(h =>
                    string.Equals(h.Codigo, t, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(h.Nome, t, StringComparison.OrdinalIgnoreCase)));
        }
        else if (entrada.Tipos is not null && entrada.Tipos.Count == 0)
        {
            pendenciaDeTipo = true;
        }


        var nomeNormalizado = Normalizar(nome);
        var enderecoNormalizado = string.IsNullOrWhiteSpace(endereco) ? null : Normalizar(endereco);

        try
        {
            candidato.Corrigir(
                nome: nome,
                endereco: endereco,
                latitude: latitude,
                longitude: longitude,
                tiposLidos: tiposLidos,
                horariosLidos: horariosLidos,
                pendenciaDeTipo: pendenciaDeTipo,
                nomeNormalizado: nomeNormalizado,
                enderecoNormalizado: enderecoNormalizado,
                agora: _relogio.GetUtcNow());
        }
        catch (Exception)
        {
            return Result.Fail<CandidatoCorrigidoResposta>(
                new ErroDeValidacao("candidato", "Dados inválidos para correção."));
        }

        await using var transacaoCorrecao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: organizacaoId,
                    AtorUsuarioId: null,
                    Acao: AcoesAuditadas.CandidatoCorrigido,
                    Entidade: EntidadesAuditadas.PontoImportado,
                    EntidadeId: candidato.Id,
                    CorrelacaoId: Guid.NewGuid(),
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "corrigido"),
                cancellationToken);

            await transacaoCorrecao.CommitAsync(cancellationToken);
        }
        catch
        {
            await transacaoCorrecao.RollbackAsync(cancellationToken);
            throw;
        }

        return Result.Ok(new CandidatoCorrigidoResposta(candidato.Id, candidato.Nome, candidato.PendenciaDeTipo));
    }

    public async Task<Result> RejeitarAsync(
        Guid organizacaoId,
        Guid? atorUsuarioId,
        Guid candidatoId,
        string motivo,
        Guid correlacaoId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Result.Fail(new ErroDeValidacao("motivo", "O motivo da rejeição é obrigatório."));
        }

        var candidato = await _dbContext.PontosImportados
            .FirstOrDefaultAsync(
                c => c.Id == candidatoId && c.OrganizacaoId == organizacaoId,
                cancellationToken);

        if (candidato is null)
        {
            return Result.Fail(new ErroNaoEncontrado("Candidato não encontrado."));
        }

        if (candidato.Situacao != SituacaoCandidato.Pendente)
        {
            return Result.Fail(
                new ErroDeConflito(CodigosDeErro.EstadoInvalido, "Somente candidato Pendente pode ser rejeitado."));
        }

        await using var transacao = await _unidadeDeTrabalho.IniciarAsync(cancellationToken);

        try
        {
            candidato.Rejeitar(motivo, _relogio.GetUtcNow());

            var duplicatas = await _dbContext.PontosImportados
                .Where(c => c.OrganizacaoId == organizacaoId && c.DuplicadoDeId == candidatoId)
                .ToListAsync(cancellationToken);
            foreach (var d in duplicatas)
            {
                d.LiberarDuplicata();
            }

            await _dbContext.SaveChangesAsync(cancellationToken);

            await _auditoria.RegistrarAsync(
                new EventoDeAuditoria(
                    OrganizacaoId: organizacaoId,
                    AtorUsuarioId: atorUsuarioId,
                    Acao: AcoesAuditadas.CandidatoRejeitado,
                    Entidade: EntidadesAuditadas.PontoImportado,
                    EntidadeId: candidato.Id,
                    CorrelacaoId: correlacaoId,
                    OcorridoEmUtc: _relogio.GetUtcNow(),
                    CamposAlterados: "rejeitado"),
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

    private static bool EhNomeDuplicado(DbUpdateException excecao)
    {
        return excecao.InnerException is SqlException sql
            && (sql.Number == 2601 || sql.Number == 2627)
            && sql.Message.Contains(IndiceDeNomeUnico, StringComparison.Ordinal);
    }

    private static string Normalizar(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            return string.Empty;
        }

        var lower = valor.Trim().ToLowerInvariant();
        var sb = new StringBuilder(lower.Length);
        foreach (var c in lower)
        {
            sb.Append(c switch
            {
                'á' or 'à' or 'ã' or 'â' => 'a',
                'é' or 'ê' => 'e',
                'í' => 'i',
                'ó' or 'ô' or 'õ' => 'o',
                'ú' => 'u',
                'ç' => 'c',
                _ => c,
            });
        }

        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
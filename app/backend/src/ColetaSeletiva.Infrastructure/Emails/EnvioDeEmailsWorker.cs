using ColetaSeletiva.Application.Emails;
using ColetaSeletiva.Domain.Emails;
using ColetaSeletiva.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ColetaSeletiva.Infrastructure.Emails;

/// <summary>
/// Worker que envia as mensagens pendentes da outbox com retry e backoff,
/// sem bloquear a transação de negócio (RF-02; DT-24).
/// </summary>
internal sealed class EnvioDeEmailsWorker : BackgroundService
{
    private readonly IServiceScopeFactory _escopos;
    private readonly OpcoesDoWorkerDeEmail _opcoes;
    private readonly ILogger<EnvioDeEmailsWorker> _logger;

    public EnvioDeEmailsWorker(
        IServiceScopeFactory escopos,
        OpcoesDoWorkerDeEmail opcoes,
        ILogger<EnvioDeEmailsWorker> logger)
    {
        _escopos = escopos;
        _opcoes = opcoes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_opcoes.Ativo)
        {
            _logger.LogInformation("Worker de e-mail desativado por configuração.");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessarLoteAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception excecao)
            {
                _logger.LogError(
                    "Falha ao processar a fila de e-mails: {Tipo}",
                    excecao.GetType().Name);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_opcoes.IntervaloSegundos), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    internal async Task ProcessarLoteAsync(CancellationToken cancellationToken)
    {
        await using var escopo = _escopos.CreateAsyncScope();
        var provedor = escopo.ServiceProvider;
        var dbContext = provedor.GetRequiredService<ColetaSeletivaDbContext>();
        var envio = provedor.GetRequiredService<IEnvioDeEmail>();
        var relogio = provedor.GetRequiredService<TimeProvider>();

        var agora = relogio.GetUtcNow();
        var pendentes = await dbContext
            .MensagensEmail
            .IgnoreQueryFilters()
            .Where(mensagem =>
                mensagem.Estado == EstadoDaMensagem.Pendente
                && mensagem.ProximaTentativaEmUtc <= agora)
            .OrderBy(mensagem => mensagem.CriadaEmUtc)
            .Take(_opcoes.TamanhoDoLote)
            .ToListAsync(cancellationToken);

        if (pendentes.Count == 0)
        {
            return;
        }

        foreach (var mensagem in pendentes)
        {
            var resultado = await envio.EnviarAsync(
                new EmailParaEnvio(
                    mensagem.Destinatario,
                    mensagem.Assunto,
                    mensagem.CorpoTexto,
                    mensagem.CorpoHtml),
                cancellationToken);

            if (resultado.IsSuccess)
            {
                mensagem.RegistrarEnvio(relogio.GetUtcNow());
                continue;
            }

            var erro = resultado.Errors.FirstOrDefault()?.Message ?? "Falha no envio.";
            var espera = TimeSpan.FromMinutes(Math.Pow(2, mensagem.Tentativas));
            mensagem.RegistrarFalha(
                erro,
                _opcoes.MaximoDeTentativas,
                relogio.GetUtcNow(),
                espera > TimeSpan.FromHours(1) ? TimeSpan.FromHours(1) : espera);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

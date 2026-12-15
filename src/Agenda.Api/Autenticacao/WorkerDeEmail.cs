using System.Security.Cryptography;
using System.Text;
using Agenda.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace Agenda.Api.Autenticacao;

public sealed class WorkerDeEmail(IServiceScopeFactory escopos, IConfiguration configuracao,
    TimeProvider relogio, ILogger<WorkerDeEmail> logger) : BackgroundService
{
    private const string Fila = "agenda.email";
    private const string Falhas = "agenda.email.falhas";

    protected override async Task ExecuteAsync(CancellationToken cancelamento)
    {
        var fabrica = new ConnectionFactory
        {
            Uri = new Uri(configuracao["FilaEmail:Uri"] ?? throw new InvalidOperationException("Informe FilaEmail__Uri.")),
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };
        while (!cancelamento.IsCancellationRequested)
        {
            try
            {
                await using var conexao = await fabrica.CreateConnectionAsync(cancelamento);
                await using var canal = await conexao.CreateChannelAsync(new CreateChannelOptions(true, true), cancelamento);
                await canal.QueueDeclareAsync(Falhas, true, false, false, cancellationToken: cancelamento);
                await canal.QueueDeclareAsync(Fila, true, false, false, new Dictionary<string, object?>
                {
                    ["x-dead-letter-exchange"] = "",
                    ["x-dead-letter-routing-key"] = Falhas
                }, cancellationToken: cancelamento);

                while (!cancelamento.IsCancellationRequested)
                {
                    var publicou = await Publicar(canal, cancelamento);
                    var consumiu = await Consumir(canal, cancelamento);
                    if (!publicou && !consumiu) await Task.Delay(TimeSpan.FromMilliseconds(750), cancelamento);
                }
            }
            catch (OperationCanceledException) when (cancelamento.IsCancellationRequested) { break; }
            catch (Exception falha)
            {
                logger.LogWarning("Worker de e-mail tentará reconectar. Tipo: {Tipo}", falha.GetType().Name);
                await Task.Delay(TimeSpan.FromSeconds(3), cancelamento);
            }
        }
    }

    private async Task<bool> Publicar(IChannel canal, CancellationToken cancelamento)
    {
        await using var escopo = escopos.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<BancoDaAgenda>();
        var agora = relogio.GetUtcNow().UtcDateTime;
        var item = await banco.EmailsPendentes
            .Where(email => email.Conteudo != null && !email.Publicado && email.ProximaTentativa <= agora)
            .OrderBy(email => email.ProximaTentativa).FirstOrDefaultAsync(cancelamento);
        if (item is null) return false;
        if (item.ExpiraEm <= agora)
        {
            item.Conteudo = null;
        }
        else
        {
            await canal.BasicPublishAsync("", Fila, true, new BasicProperties
            {
                Persistent = true, MessageId = item.Id.ToString("D")
            }, Encoding.UTF8.GetBytes(item.Id.ToString("D")), cancelamento);
            item.Publicado = true;
        }
        await banco.SaveChangesAsync(cancelamento);
        return true;
    }

    private async Task<bool> Consumir(IChannel canal, CancellationToken cancelamento)
    {
        var mensagem = await canal.BasicGetAsync(Fila, autoAck: false, cancellationToken: cancelamento);
        if (mensagem is null) return false;
        if (!Guid.TryParse(Encoding.UTF8.GetString(mensagem.Body.Span), out var id))
        {
            await canal.BasicNackAsync(mensagem.DeliveryTag, false, false, cancelamento);
            return true;
        }
        await using var escopo = escopos.CreateAsyncScope();
        var banco = escopo.ServiceProvider.GetRequiredService<BancoDaAgenda>();
        var entrega = escopo.ServiceProvider.GetRequiredService<EntregaTransacional>();
        var item = await banco.EmailsPendentes.FindAsync([id], cancelamento);
        var agora = relogio.GetUtcNow().UtcDateTime;
        var falhaDefinitiva = false;
        if (item?.Conteudo is { } conteudo && item.ProximaTentativa <= agora)
        {
            if (item.ExpiraEm <= agora)
            {
                item.Conteudo = null;
            }
            else
            {
                try
                {
                    var dados = entrega.Ler(conteudo);
                    await entrega.Enviar(dados.Email, dados.Token, dados.Finalidade, cancelamento);

                    if (item.RegistroId is long registroId &&
                        await banco.RegistrosPendentes.FindAsync([registroId], cancelamento) is { } registro)
                        registro.Enviado = true;

                    item.Conteudo = null;
                }
                catch (Exception falha) when (falha is FalhaNoEnvioDeEmail or CryptographicException)
                {
                    item.Tentativas++;
                    falhaDefinitiva = falha is CryptographicException || item.Tentativas >= 4;
                    if (falhaDefinitiva) item.Conteudo = null;
                    else
                    {
                        item.Publicado = false;
                        item.ProximaTentativa = agora.AddSeconds(5 * (1 << (item.Tentativas - 1)));
                    }
                    logger.LogWarning("Falha no evento de e-mail {Evento}, tentativa {Tentativa}, definitiva {Definitiva}",
                        item.Id, item.Tentativas, falhaDefinitiva);
                }
            }

            await banco.SaveChangesAsync(cancelamento);
        }

        if (falhaDefinitiva) await canal.BasicNackAsync(mensagem.DeliveryTag, false, false, cancelamento);
        else await canal.BasicAckAsync(mensagem.DeliveryTag, false, cancelamento);
        return true;
    }
}

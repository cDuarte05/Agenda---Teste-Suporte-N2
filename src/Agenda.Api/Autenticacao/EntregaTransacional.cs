using System.Text.Json;
using Agenda.Api.Infraestrutura;
using Microsoft.AspNetCore.DataProtection;

namespace Agenda.Api.Autenticacao;

public sealed class EntregaTransacional(BancoDaAgenda banco, IEnviadorDeEmail enviador,
    IDataProtectionProvider protecao, IConfiguration configuracao, TimeProvider relogio)
{
    private IDataProtector Protetor => protecao.CreateProtector("Agenda.Outbox.Email.v1");
    public bool UsaFila => configuracao.GetValue<bool>("FilaEmail:Ativa");

    public void Enfileirar(string email, string token, string finalidade, DateTime expiraEm, long? registroId = null)
    {
        banco.EmailsPendentes.Add(new EmailPendente
        {
            Id = Guid.NewGuid(),
            Conteudo = Protetor.Protect(JsonSerializer.Serialize(new DadosDeEntrega(email, token, finalidade))),
            ExpiraEm = expiraEm,
            ProximaTentativa = relogio.GetUtcNow().UtcDateTime,
            RegistroId = registroId
        });
    }

    internal DadosDeEntrega Ler(string conteudo) =>
        JsonSerializer.Deserialize<DadosDeEntrega>(Protetor.Unprotect(conteudo))!;

    public Task Enviar(string email, string token, string finalidade, CancellationToken cancelamento) =>
        finalidade == "cadastro"
            ? enviador.EnviarVerificacaoAsync(email, token, cancelamento)
            : enviador.EnviarRecuperacaoAsync(email, token, cancelamento);
}

internal sealed record DadosDeEntrega(string Email, string Token, string Finalidade);

public sealed class EmailPendente
{
    public Guid Id { get; set; }
    public string? Conteudo { get; set; }
    public DateTime ExpiraEm { get; set; }
    public DateTime ProximaTentativa { get; set; }
    public long? RegistroId { get; set; }
    public int Tentativas { get; set; }
    public bool Publicado { get; set; }
}

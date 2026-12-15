namespace Agenda.Api.Autenticacao;

public sealed class RegistroPendente
{
    public long Id { get; private set; }
    public required string Email { get; init; }
    public required string EmailNormalizado { get; init; }
    public required string HashToken { get; init; }
    public DateTime CriadoEm { get; init; }
    public DateTime ExpiraEm { get; set; }
    public bool Enviado { get; set; }
    public string? HashAutorizacao { get; set; }
    public DateTime? AutorizacaoExpiraEm { get; set; }
    public bool Concluido { get; set; }
}

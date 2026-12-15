namespace Agenda.Api.Perfis;

public sealed class MidiaDaAgenda
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string UsuarioId { get; init; }
    public Guid? ContatoId { get; init; }
    public required string Finalidade { get; init; }
    public required string Tipo { get; init; }
    public required byte[] Dados { get; init; }
}

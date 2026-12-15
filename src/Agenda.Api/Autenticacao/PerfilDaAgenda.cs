using System.ComponentModel.DataAnnotations;

namespace Agenda.Api.Autenticacao;

public sealed class PerfilDaAgenda
{
    [Key]
    public required string UsuarioId { get; init; }
    public required string Nome { get; init; }
    public required string PaisTelefone { get; init; }
}

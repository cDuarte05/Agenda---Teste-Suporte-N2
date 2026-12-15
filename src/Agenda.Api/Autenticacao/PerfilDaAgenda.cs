using System.ComponentModel.DataAnnotations;

namespace Agenda.Api.Autenticacao;

public sealed class PerfilDaAgenda
{
    [Key]
    public required string UsuarioId { get; init; }
    public required string Nome { get; set; }
    public required string PaisTelefone { get; set; }
    public string Tema { get; set; } = "claro";
    public string PapelDeParede { get; set; } = "padrao";
}

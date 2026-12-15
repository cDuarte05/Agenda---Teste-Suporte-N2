namespace Agenda.Api.Contatos;

public sealed class Contato
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public required string ProprietarioId { get; init; }
    public string Nome { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Telefone { get; private set; } = "";
    public string PaisTelefone { get; private set; } = "BR";
    public string NomeNormalizado { get; private set; } = "";

    public void Atualizar(DadosContato dados)
    {
        Nome = dados.Nome!.Trim();
        NomeNormalizado = Nome.ToUpperInvariant();
        Email = dados.Email!.Trim().ToLowerInvariant();
        var telefone = TelefoneInternacional.DeContato(dados.Telefone, dados.PaisTelefone)!;
        Telefone = telefone.Digitos;
        PaisTelefone = telefone.Pais;
    }

    public ContatoDto ParaDto() => new(Id, Nome, Email, "+" + Telefone, PaisTelefone);
}

public sealed record DadosContato(string? Nome, string? Email, string? Telefone, string? PaisTelefone = null);
public sealed record ContatoDto(Guid Id, string Nome, string Email, string Telefone, string PaisTelefone, Guid? AvatarId = null);
public sealed record PaginaDeContatos(List<ContatoDto> Itens, int Total, int Pagina, int Tamanho);

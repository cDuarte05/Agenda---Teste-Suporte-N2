namespace Agenda.Api.Contatos;

public sealed class Contato
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public required string ProprietarioId { get; init; }
    public string Nome { get; private set; } = "";
    public string Email { get; private set; } = "";
    public string Telefone { get; private set; } = "";
    public string NomeNormalizado { get; private set; } = "";

    public void Atualizar(DadosContato dados)
    {
        Nome = dados.Nome!.Trim();
        NomeNormalizado = Nome.ToUpperInvariant();
        Email = dados.Email!.Trim().ToLowerInvariant();
        Telefone = "+55" + TelefoneBrasileiro.NumeroNacional(dados.Telefone!);
    }

    public ContatoDto ParaDto() => new(Id, Nome, Email, Telefone);
}

public sealed record DadosContato(string? Nome, string? Email, string? Telefone);
public sealed record ContatoDto(Guid Id, string Nome, string Email, string Telefone);
public sealed record PaginaDeContatos(List<ContatoDto> Itens, int Total, int Pagina, int Tamanho);

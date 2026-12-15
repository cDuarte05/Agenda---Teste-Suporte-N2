using Agenda.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Contatos;

public sealed class ConsultasDeContatos(BancoDaAgenda banco)
{
    private IQueryable<Contato> DaAgenda(string proprietario) =>
        banco.Contatos.AsNoTracking().Where(c => c.ProprietarioId == proprietario);

    public Task<ContatoDto?> ObterAsync(string proprietario, Guid id, CancellationToken cancelamento) =>
        DaAgenda(proprietario).Where(c => c.Id == id)
            .Select(c => new ContatoDto(c.Id, c.Nome, c.Email, "+" + c.Telefone, c.PaisTelefone,
                banco.Midias.Where(m => m.UsuarioId == proprietario && m.ContatoId == c.Id).Select(m => (Guid?)m.Id).FirstOrDefault()))
            .SingleOrDefaultAsync(cancelamento);

    public async Task<PaginaDeContatos> ListarAsync(
        string proprietario, string? busca, int pagina, int tamanho, CancellationToken cancelamento)
    {
        var contatos = DaAgenda(proprietario);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim().ToUpperInvariant();
            var email = busca.Trim().ToLowerInvariant();
            var telefone = TelefoneInternacional.ApenasDigitos(busca);
            var buscarTelefone = telefone.Length > 0 && !busca.Any(char.IsLetter);
            contatos = contatos.Where(c => c.NomeNormalizado.Contains(termo) || c.Email.Contains(email) ||
                (buscarTelefone && c.Telefone.Contains(telefone)));
        }

        var total = await contatos.CountAsync(cancelamento);
        var itens = await contatos.OrderBy(c => c.NomeNormalizado).ThenBy(c => c.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(c => new ContatoDto(c.Id, c.Nome, c.Email, "+" + c.Telefone, c.PaisTelefone,
                banco.Midias.Where(m => m.UsuarioId == proprietario && m.ContatoId == c.Id).Select(m => (Guid?)m.Id).FirstOrDefault()))
            .ToListAsync(cancelamento);
        return new(itens, total, pagina, tamanho);
    }
}

using Agenda.Api.Infraestrutura;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Contatos;

public interface IRepositorioDeContatos
{
    Task<Contato?> ObterAsync(string proprietario, Guid id, CancellationToken cancelamento);
    void Adicionar(Contato contato);
    void Remover(Contato contato);
    Task SalvarAsync(CancellationToken cancelamento);
}

public sealed class RepositorioDeContatos(BancoDaAgenda banco) : IRepositorioDeContatos
{
    public Task<Contato?> ObterAsync(string proprietario, Guid id, CancellationToken cancelamento) =>
        banco.Contatos.SingleOrDefaultAsync(c => c.ProprietarioId == proprietario && c.Id == id, cancelamento);

    public void Adicionar(Contato contato) => banco.Contatos.Add(contato);
    public void Remover(Contato contato) => banco.Contatos.Remove(contato);

    public async Task SalvarAsync(CancellationToken cancelamento)
    {
        try
        {
            await banco.SaveChangesAsync(cancelamento);
        }
        catch (DbUpdateException erro) when (erro.InnerException is SqliteException
            { SqliteExtendedErrorCode: 2067 } sqlite &&
            sqlite.Message.Contains("Contatos.ProprietarioId, Contatos.Email", StringComparison.Ordinal))
        {
            throw new EmailJaCadastradoException(erro);
        }
    }
}

public sealed class EmailJaCadastradoException(Exception causa)
    : Exception("Já existe um contato com esse e-mail na sua agenda.", causa);

public sealed class ComandosDeContatos(IRepositorioDeContatos repositorio)
{
    public async Task<ContatoDto> CriarAsync(string proprietario, DadosContato dados, CancellationToken cancelamento)
    {
        var contato = new Contato { ProprietarioId = proprietario };
        contato.Atualizar(dados);
        repositorio.Adicionar(contato);
        await repositorio.SalvarAsync(cancelamento);
        return contato.ParaDto();
    }

    public async Task<ContatoDto?> EditarAsync(string proprietario, Guid id, DadosContato dados, CancellationToken cancelamento)
    {
        var contato = await repositorio.ObterAsync(proprietario, id, cancelamento);
        if (contato is null) return null;

        contato.Atualizar(dados);
        await repositorio.SalvarAsync(cancelamento);
        return contato.ParaDto();
    }

    public async Task<bool> ExcluirAsync(string proprietario, Guid id, CancellationToken cancelamento)
    {
        var contato = await repositorio.ObterAsync(proprietario, id, cancelamento);
        if (contato is null) return false;

        repositorio.Remover(contato);
        await repositorio.SalvarAsync(cancelamento);
        return true;
    }
}

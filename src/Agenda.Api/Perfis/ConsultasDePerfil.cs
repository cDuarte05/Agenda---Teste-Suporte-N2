using Agenda.Api.Autenticacao;
using Agenda.Api.Infraestrutura;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Perfis;

public sealed class ConsultasDePerfil(BancoDaAgenda banco)
{
    public Task<PerfilDaAgenda?> Consultar(string usuario, CancellationToken cancelamento) =>
        banco.Database.GetDbConnection().QuerySingleOrDefaultAsync<PerfilDaAgenda>(new CommandDefinition(
            $"""
                SELECT "UsuarioId", "Nome", "PaisTelefone", "Tema", "PapelDeParede"
                FROM {banco.Tabela("PerfisDaAgenda")} WHERE "UsuarioId" = @Usuario
                """,
            new { Usuario = usuario }, cancellationToken: cancelamento));

    public async Task<Guid?> IdDaMidia(string usuario, string finalidade, CancellationToken cancelamento)
    {
        var id = await banco.Database.GetDbConnection().QuerySingleOrDefaultAsync<string>(new CommandDefinition(
            $"""
                SELECT CAST("Id" AS text) FROM {banco.Tabela("Midias")}
                WHERE "UsuarioId" = @Usuario AND "Finalidade" = @Finalidade
                """,
            new { Usuario = usuario, Finalidade = finalidade }, cancellationToken: cancelamento));
        return id is null ? null : Guid.Parse(id);
    }

    public Task<ArquivoDaAgenda?> Midia(string usuario, Guid id, CancellationToken cancelamento) =>
        banco.Database.GetDbConnection().QuerySingleOrDefaultAsync<ArquivoDaAgenda>(new CommandDefinition(
            $"""SELECT "Dados", "Tipo" FROM {banco.Tabela("Midias")} WHERE "Id" = @Id AND "UsuarioId" = @Usuario""",
            new { Usuario = usuario, Id = id }, cancellationToken: cancelamento));
}

public sealed class ArquivoDaAgenda
{
    public byte[] Dados { get; init; } = [];
    public string Tipo { get; init; } = "";
}

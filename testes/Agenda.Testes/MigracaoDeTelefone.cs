using Agenda.Api.Infraestrutura;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Agenda.Testes;

public sealed class MigracaoDeTelefone
{
    [Fact]
    public async Task PerfilExistenteRecebePreferenciasPadrao()
    {
        await using var conexao = new SqliteConnection("Data Source=:memory:");
        await conexao.OpenAsync();
        var opcoes = new DbContextOptionsBuilder<BancoDaAgenda>().UseSqlite(conexao).Options;
        await using var banco = new BancoDaAgenda(opcoes);
        await banco.GetService<IMigrator>().MigrateAsync("20261215002434_CadastrarComVerificacaoEddi");
        await banco.Database.ExecuteSqlRawAsync("""
            INSERT INTO AspNetUsers (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES ('dono', 1, 0, 0, 0, 0);
            INSERT INTO PerfisDaAgenda (UsuarioId, Nome, PaisTelefone) VALUES ('dono', 'Ana', 'BR');
            """);
        await banco.Database.MigrateAsync();
        var perfil = await banco.PerfisDaAgenda.SingleAsync();
        Assert.Equal("Ana", perfil.Nome);
        Assert.Equal("claro", perfil.Tema);
        Assert.Equal("padrao", perfil.PapelDeParede);
    }

    [Fact]
    public async Task PreservaContatoAoAtualizarBancoAnterior()
    {
        await using var conexao = new SqliteConnection("Data Source=:memory:");
        await conexao.OpenAsync();
        var opcoes = new DbContextOptionsBuilder<BancoDaAgenda>().UseSqlite(conexao).Options;
        await using var banco = new BancoDaAgenda(opcoes);
        await banco.GetService<IMigrator>().MigrateAsync("20261214233129_CriarAgenda");

        await banco.Database.ExecuteSqlRawAsync("""
            INSERT INTO AspNetUsers (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES ('dono', 0, 0, 0, 0, 0);
            INSERT INTO Contatos (Id, ProprietarioId, Nome, Email, Telefone, NomeNormalizado)
            VALUES ('00000000-0000-0000-0000-000000000001', 'dono', 'Ana', 'ana@example.com', '+5511987654321', 'ANA');
            """);

        await banco.Database.MigrateAsync();
        var contato = await banco.Contatos.SingleAsync();
        Assert.Equal("5511987654321", contato.Telefone);
        Assert.Equal("BR", contato.PaisTelefone);
        Assert.Equal("+5511987654321", contato.ParaDto().Telefone);
    }
}

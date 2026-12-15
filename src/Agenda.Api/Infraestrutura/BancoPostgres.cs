using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agenda.Api.Infraestrutura;

public sealed class BancoPostgres(DbContextOptions<BancoPostgres> opcoes) : BancoDaAgenda(opcoes)
{
    internal static void Configurar(DbContextOptionsBuilder opcoes, string conexao) =>
        opcoes.UseNpgsql(conexao, postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "agenda"));

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);
        modelo.HasDefaultSchema("agenda");
    }
}

public sealed class FabricaDoBancoPostgres : IDesignTimeDbContextFactory<BancoPostgres>
{
    public BancoPostgres CreateDbContext(string[] args)
    {
        var opcoes = new DbContextOptionsBuilder<BancoPostgres>();
        BancoPostgres.Configurar(opcoes, Environment.GetEnvironmentVariable("ConnectionStrings__Agenda")
            ?? "Host=localhost;Database=agenda");
        return new BancoPostgres(opcoes.Options);
    }
}

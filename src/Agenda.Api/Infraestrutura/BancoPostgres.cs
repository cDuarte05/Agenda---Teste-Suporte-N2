using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Agenda.Api.Infraestrutura;

public sealed class BancoPostgres(DbContextOptions<BancoPostgres> opcoes) : BancoDaAgenda(opcoes)
{
    internal static void Configurar(DbContextOptionsBuilder opcoes, string conexao)
    {
        var parametros = new NpgsqlConnectionStringBuilder(conexao);
        var certificado = Path.Combine(AppContext.BaseDirectory, "certificados", "supabase-ca.crt");
        if (parametros.Host?.EndsWith(".pooler.supabase.com", StringComparison.OrdinalIgnoreCase) == true &&
            parametros.SslMode is SslMode.VerifyFull && string.IsNullOrEmpty(parametros.RootCertificate) &&
            File.Exists(certificado))
            parametros.RootCertificate = certificado;

        opcoes.UseNpgsql(parametros.ConnectionString,
            postgres => postgres.MigrationsHistoryTable("__EFMigrationsHistory", "agenda"));
    }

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

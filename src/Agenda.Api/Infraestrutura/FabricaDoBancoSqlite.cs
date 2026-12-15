using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Agenda.Api.Infraestrutura;

public sealed class FabricaDoBancoSqlite : IDesignTimeDbContextFactory<BancoDaAgenda>
{
    public BancoDaAgenda CreateDbContext(string[] args)
    {
        var opcoes = new DbContextOptionsBuilder<BancoDaAgenda>()
            .UseSqlite("Data Source=agenda.db");
        return new BancoDaAgenda(opcoes.Options);
    }
}

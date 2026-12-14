using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Infraestrutura;

public sealed class BancoDaAgenda(DbContextOptions<BancoDaAgenda> opcoes) : IdentityDbContext<IdentityUser>(opcoes)
{
    public DbSet<Contato> Contatos => Set<Contato>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);
        var contatos = modelo.Entity<Contato>();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.Email }).IsUnique();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.NomeNormalizado, contato.Id });
        contatos.HasOne<IdentityUser>().WithMany().HasForeignKey(contato => contato.ProprietarioId);
    }
}

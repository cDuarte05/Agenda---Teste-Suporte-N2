using Agenda.Api.Contatos;
using Agenda.Api.Autenticacao;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Infraestrutura;

public sealed class BancoDaAgenda(DbContextOptions<BancoDaAgenda> opcoes) : IdentityDbContext<IdentityUser>(opcoes)
{
    public DbSet<Contato> Contatos => Set<Contato>();
    public DbSet<RegistroPendente> RegistrosPendentes => Set<RegistroPendente>();
    public DbSet<PerfilDaAgenda> PerfisDaAgenda => Set<PerfilDaAgenda>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);
        var registros = modelo.Entity<RegistroPendente>();
        registros.HasIndex(registro => registro.HashToken).IsUnique();
        registros.HasIndex(registro => registro.HashAutorizacao).IsUnique();
        registros.HasIndex(registro => new { registro.EmailNormalizado, registro.Id });
        modelo.Entity<PerfilDaAgenda>().HasOne<IdentityUser>().WithOne()
            .HasForeignKey<PerfilDaAgenda>(perfil => perfil.UsuarioId);
        var contatos = modelo.Entity<Contato>();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.Email }).IsUnique();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.NomeNormalizado, contato.Id });
        contatos.HasOne<IdentityUser>().WithMany().HasForeignKey(contato => contato.ProprietarioId);
    }
}

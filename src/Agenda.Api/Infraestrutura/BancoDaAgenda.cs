using Agenda.Api.Contatos;
using Agenda.Api.Autenticacao;
using Agenda.Api.Perfis;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Infraestrutura;

public class BancoDaAgenda : IdentityDbContext<IdentityUser>
{
    public BancoDaAgenda(DbContextOptions<BancoDaAgenda> opcoes) : base(opcoes) { }
    protected BancoDaAgenda(DbContextOptions opcoes) : base(opcoes) { }
    public DbSet<RecuperacaoPendente> Recuperacoes => Set<RecuperacaoPendente>();
    public DbSet<EmailPendente> EmailsPendentes => Set<EmailPendente>();
    public DbSet<Contato> Contatos => Set<Contato>();
    public DbSet<RegistroPendente> RegistrosPendentes => Set<RegistroPendente>();
    public DbSet<PerfilDaAgenda> PerfisDaAgenda => Set<PerfilDaAgenda>();
    public DbSet<MidiaDaAgenda> Midias => Set<MidiaDaAgenda>();

    internal string Tabela(string nome) => this is BancoPostgres ? $"agenda.\"{nome}\"" : $"\"{nome}\"";

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);
        modelo.Entity<RecuperacaoPendente>().HasKey(item => item.Hash);
        modelo.Entity<RecuperacaoPendente>().HasIndex(item => new { item.UsuarioId, item.ExpiraEm });
        modelo.Entity<EmailPendente>().HasIndex(item => new { item.Publicado, item.ProximaTentativa });
        var registros = modelo.Entity<RegistroPendente>();
        registros.HasIndex(registro => registro.HashToken).IsUnique();
        registros.HasIndex(registro => registro.HashAutorizacao).IsUnique();
        registros.HasIndex(registro => new { registro.EmailNormalizado, registro.Id });
        modelo.Entity<PerfilDaAgenda>().HasOne<IdentityUser>().WithOne()
            .HasForeignKey<PerfilDaAgenda>(perfil => perfil.UsuarioId);
        var midias = modelo.Entity<MidiaDaAgenda>();
        midias.HasOne<IdentityUser>().WithMany().HasForeignKey(midia => midia.UsuarioId);
        midias.HasOne<Contato>().WithMany().HasForeignKey(midia => midia.ContatoId).OnDelete(DeleteBehavior.Cascade);
        midias.HasIndex(midia => new { midia.UsuarioId, midia.Finalidade, midia.ContatoId });
        var contatos = modelo.Entity<Contato>();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.Email }).IsUnique();
        contatos.HasIndex(contato => new { contato.ProprietarioId, contato.NomeNormalizado, contato.Id });
        contatos.HasOne<IdentityUser>().WithMany().HasForeignKey(contato => contato.ProprietarioId);
    }
}

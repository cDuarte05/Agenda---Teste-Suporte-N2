using Agenda.Api.Autenticacao;
using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Infraestrutura;

public static class Demonstracao
{
    private const string EmailDaAgendaDeExemplo = "henrique.n2@example.com";
    private const string SenhaDaAgendaDeExemplo = "AgendaDemo!2026";

    private static readonly DadosContato[] Exemplos =
    [
        new("Diretoria de TI", "diretoria.ti@example.com", "+12025550101", "US"),
        new("Coordenação de Service Desk", "service.desk@example.com", "+12025550105", "US"),
        new("Infraestrutura e Redes", "infra.redes@example.com", "+12025550109", "US"),
        new("Operações de Segurança", "seguranca@example.com", "+12025550112", "US"),
        new("Plantão de Aplicações N3", "escalonamento.n3@example.com", "+12025550118", "US")
    ];

    internal static IEnumerable<Contato> CriarContatosDeExemplo(string proprietario)
    {
        foreach (var exemplo in Exemplos)
        {
            var contato = new Contato { ProprietarioId = proprietario };
            contato.Atualizar(exemplo);
            yield return contato;
        }
    }

    public static async Task PrepararAsync(UserManager<IdentityUser> usuarios, BancoDaAgenda banco)
    {
        foreach (var email in new[] { "analista@example.com", "revisor@example.com" })
        {
            var existente = await usuarios.FindByNameAsync(email);
            if (existente is not null)
            {
                if (!existente.EmailConfirmed)
                {
                    existente.EmailConfirmed = true;
                    await usuarios.UpdateAsync(existente);
                }
                continue;
            }

            var resultado = await usuarios.CreateAsync(
                new IdentityUser { UserName = email, Email = email, EmailConfirmed = true }, "Agenda-N2!2026");
            if (!resultado.Succeeded)
                throw new InvalidOperationException("Não foi possível criar a conta de demonstração.");
        }

        if (await usuarios.FindByEmailAsync(EmailDaAgendaDeExemplo) is not null) return;

        await using var transacao = await banco.Database.BeginTransactionAsync();
        var demonstracao = new IdentityUser
        {
            UserName = EmailDaAgendaDeExemplo, Email = EmailDaAgendaDeExemplo,
            EmailConfirmed = true, PhoneNumber = "12025550100"
        };
        var criacao = await usuarios.CreateAsync(demonstracao, SenhaDaAgendaDeExemplo);
        if (!criacao.Succeeded)
            throw new InvalidOperationException("Não foi possível criar a agenda de exemplo.");

        banco.PerfisDaAgenda.Add(new PerfilDaAgenda
        {
            UsuarioId = demonstracao.Id, Nome = "Henrique Suporte N2", PaisTelefone = "US"
        });
        banco.Contatos.AddRange(CriarContatosDeExemplo(demonstracao.Id));
        await banco.SaveChangesAsync();
        await transacao.CommitAsync();
    }
}

using Microsoft.AspNetCore.Identity;

namespace Agenda.Api.Infraestrutura;

public static class Demonstracao
{
    public static async Task PrepararAsync(UserManager<IdentityUser> usuarios)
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
    }
}

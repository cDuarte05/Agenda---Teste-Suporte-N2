using Microsoft.AspNetCore.Identity;

namespace Agenda.Api.Infraestrutura;

public static class Demonstracao
{
    public static async Task PrepararAsync(UserManager<IdentityUser> usuarios)
    {
        foreach (var email in new[] { "analista@example.com", "revisor@example.com" })
        {
            if (await usuarios.FindByNameAsync(email) is not null) continue;

            var resultado = await usuarios.CreateAsync(
                new IdentityUser { UserName = email, Email = email }, "Agenda-N2!2026");
            if (!resultado.Succeeded)
                throw new InvalidOperationException("Não foi possível criar a conta de demonstração.");
        }
    }
}

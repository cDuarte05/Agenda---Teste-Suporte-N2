using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Agenda.Api.Autenticacao;

public sealed class ValidarAntiforgery(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext contexto)
    {
        var http = contexto.HttpContext;
        var metodo = http.Request.Method;
        if (HttpMethods.IsGet(metodo) || HttpMethods.IsHead(metodo) ||
            HttpMethods.IsOptions(metodo) || HttpMethods.IsTrace(metodo)) return;

        // O esquema JWT só usa o cookie quando o header Authorization está ausente.
        if (http.User.Identity?.IsAuthenticated == true &&
            http.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return;

        try { await antiforgery.ValidateRequestAsync(http); }
        catch (AntiforgeryValidationException) { contexto.Result = new BadRequestResult(); }
    }
}

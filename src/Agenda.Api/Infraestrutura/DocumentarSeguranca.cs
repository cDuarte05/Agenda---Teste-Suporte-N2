using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Agenda.Api.Infraestrutura;

public sealed class DocumentarSeguranca : IOperationFilter
{
    public void Apply(OpenApiOperation operacao, OperationFilterContext contexto)
    {
        var metadados = contexto.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (!metadados.OfType<IAuthorizeData>().Any() || metadados.OfType<IAllowAnonymous>().Any())
            operacao.Security = [];
        else
            operacao.Responses?.TryAdd("401", new OpenApiResponse { Description = "Sessão ou token JWT inválido, expirado ou revogado." });
    }
}

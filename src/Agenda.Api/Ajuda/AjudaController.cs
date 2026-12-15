using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Agenda.Api.Ajuda;

[ApiController, Authorize, Route("api/ajuda"), EnableRateLimiting("ajuda")]
[ResponseCache(NoStore = true)]
public sealed partial class AjudaController(BaseDeSuporte baseDeSuporte, SintetizadorGroq sintetizador) : ControllerBase
{
    [HttpPost("consultas")]
    public async Task<ActionResult<ResultadoDeAjuda>> Consultar(ConsultaDeAjuda consulta, CancellationToken cancelamento)
    {
        var pergunta = consulta.Pergunta.Trim();
        if (DadosPessoais().IsMatch(pergunta))
            return BadRequest(new ProblemDetails { Title = "Descreva o problema sem endereços, telefones ou credenciais." });

        var fontes = baseDeSuporte.Buscar(pergunta);
        if (fontes.Count == 0)
            return new ResultadoDeAjuda("Não encontrei um artigo relacionado. Descreva o que aconteceu ou informe o código do erro.",
                "sem-fontes", []);

        var sintese = await sintetizador.GerarAsync(baseDeSuporte.Contextualizar(pergunta, fontes), fontes, cancelamento);
        return sintese is null
            ? new ResultadoDeAjuda("Consulte os trechos da base de suporte abaixo.", "artigos", fontes)
            : new ResultadoDeAjuda(sintese.Resposta, "gerado", fontes.Where(fonte => sintese.Fontes.Contains(fonte.Id)).ToArray());
    }

    [GeneratedRegex(@"@|\p{Nd}(?:[\s().+\-]*\p{Nd}){7,}|\b(?:bearer|api[_ -]?key|token|senha)\s*[:=]", RegexOptions.IgnoreCase)]
    private static partial Regex DadosPessoais();
}

public sealed record ConsultaDeAjuda([Required, StringLength(300, MinimumLength = 3)] string Pergunta);
public sealed record ResultadoDeAjuda(string Resposta, string Modo, IReadOnlyList<FonteDeSuporte> Fontes);

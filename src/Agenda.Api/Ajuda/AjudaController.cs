using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Agenda.Api.Ajuda;

[ApiController, Authorize, Route("api/ajuda"), EnableRateLimiting("ajuda")]
[ResponseCache(NoStore = true)]
public sealed class AjudaController(BaseDeSuporte baseDeSuporte, RecuperadorDeSuporte recuperador,
    SintetizadorGroq sintetizador, ILogger<AjudaController> logger) : ControllerBase
{
    [HttpPost("consultas")]
    public async Task<ActionResult<ResultadoDeAjuda>> Consultar(ConsultaDeAjuda consulta, CancellationToken cancelamento)
    {
        var inicio = Stopwatch.GetTimestamp();
        var pergunta = consulta.Pergunta.Trim();
        var (fontes, recuperacao) = await recuperador.Buscar(pergunta, cancelamento);
        ResultadoDeAjuda resultado;

        if (fontes.Count == 0)
        {
            resultado = new("Não encontrei um artigo relacionado. Descreva o que aconteceu ou informe o código do erro.",
                "sem-fontes", [], recuperacao);
        }
        else
        {
            var termos = baseDeSuporte.Contextualizar(pergunta, fontes);
            if (termos.Length == 0) termos = baseDeSuporte.ConsultaVetorial(pergunta);
            var sintese = await sintetizador.GerarAsync(termos, fontes, cancelamento);
            resultado = sintese is null
                ? new("Consulte os trechos da base de suporte abaixo.", "artigos", fontes, recuperacao)
                : new(sintese.Resposta, "gerado",
                    fontes.Where(fonte => sintese.Fontes.Contains(fonte.Id)).ToArray(), recuperacao);
        }

        logger.LogInformation("Consulta de ajuda {Modo}, recuperação {Recuperacao}, fontes {Fontes}, duração {DuracaoMs} ms",
            resultado.Modo, resultado.Recuperacao, resultado.Fontes.Count, Stopwatch.GetElapsedTime(inicio).TotalMilliseconds);
        return resultado;
    }
}

public sealed record ConsultaDeAjuda([Required, StringLength(300, MinimumLength = 3)] string Pergunta);
public sealed record ResultadoDeAjuda(string Resposta, string Modo, IReadOnlyList<FonteDeSuporte> Fontes, string Recuperacao);

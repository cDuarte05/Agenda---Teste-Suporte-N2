using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Agenda.Api.Contatos;

[ApiController]
[Authorize]
[Route("api/contatos")]
public sealed class ContatosController(
    ComandosDeContatos comandos, ConsultasDeContatos consultas, IValidator<DadosContato> validador,
    ILogger<ContatosController> logger, IConfiguration configuracao) : Controller
{
    private string Proprietario => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public Task<PaginaDeContatos> Listar(CancellationToken cancelamento,
        [MaxLength(120)] string? busca = null, [Range(1, 100_000)] int pagina = 1,
        [Range(1, 100)] int tamanho = 20) =>
        consultas.ListarAsync(Proprietario, busca, pagina, tamanho, cancelamento);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ContatoDto>> Obter(Guid id, CancellationToken cancelamento)
    {
        var contato = await consultas.ObterAsync(Proprietario, id, cancelamento);
        return contato is null ? NotFound() : Ok(contato);
    }

    [HttpPost]
    [ProducesResponseType<ContatoDto>(201)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Criar(DadosContato dados, CancellationToken cancelamento)
    {
        if (!await ValidarAsync(dados, cancelamento)) return ValidationProblem(ModelState);
        var contato = await comandos.CriarAsync(Proprietario, dados, cancelamento);
        if (Uri.TryCreate(configuracao["APP_BASE_URL"], UriKind.Absolute, out var origem))
        {
            var localizacao = Url.Action(nameof(Obter), null, new { contato.Id }, origem.Scheme, origem.Authority)!;
            return Created(localizacao, contato);
        }

        return CreatedAtAction(nameof(Obter), new { contato.Id }, contato);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ContatoDto>(200)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Editar(Guid id, DadosContato dados, CancellationToken cancelamento)
    {
        if (!await ValidarAsync(dados, cancelamento)) return ValidationProblem(ModelState);
        var contato = await comandos.EditarAsync(Proprietario, id, dados, cancelamento);
        return contato is null ? NotFound() : Ok(contato);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken cancelamento) =>
        await comandos.ExcluirAsync(Proprietario, id, cancelamento) ? NoContent() : NotFound();

    public override void OnActionExecuted(ActionExecutedContext contexto)
    {
        if (contexto.Exception is EmailJaCadastradoException erro)
        {
            const string codigo = "EMAIL_JA_CADASTRADO";
            logger.LogInformation("Conflito de cadastro {Codigo} em {Operacao}, traceId {TraceId}",
                codigo, Request.Method, HttpContext.TraceIdentifier);
            contexto.Result = Problem(title: erro.Message, statusCode: 409,
                extensions: new Dictionary<string, object?> { ["codigo"] = codigo });
            contexto.ExceptionHandled = true;
        }
    }

    private async Task<bool> ValidarAsync(DadosContato dados, CancellationToken cancelamento)
    {
        var resultado = await validador.ValidateAsync(dados, cancelamento);
        foreach (var erro in resultado.Errors)
            ModelState.AddModelError(erro.PropertyName, erro.ErrorMessage);
        return resultado.IsValid;
    }
}

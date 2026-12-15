using System.ComponentModel.DataAnnotations;
using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Agenda.Api.Autenticacao;

[ApiController, AllowAnonymous, Route("api/cadastro")]
[ResponseCache(NoStore = true)]
public sealed class CadastroController(ServicoDeCadastro cadastro, IWebHostEnvironment ambiente,
    IConfiguration configuracao, ILogger<CadastroController> logger) : ControllerBase
{
    private const string CookieCadastro = "Agenda.Cadastro";

    [HttpPost("solicitacoes"), EnableRateLimiting("solicitacoes-de-cadastro")]
    public async Task<IActionResult> Solicitar(SolicitacaoDeCadastro dados, CancellationToken cancelamento)
    {
        try
        {
            if (!await cadastro.SolicitarAsync(dados.Email, cancelamento))
                return Problema(429, "Muitas solicitações. Aguarde alguns minutos.", "REGISTRO_LIMITE");
            return Accepted(new { mensagem = "Se o endereço estiver disponível, você receberá um e-mail para continuar." });
        }
        catch (FalhaNoEnvioDeEmail)
        {
            logger.LogWarning("Transporte de e-mail indisponível, traceId {TraceId}", HttpContext.TraceIdentifier);
            return Problema(503, "O envio de e-mail está indisponível. Tente novamente.", "EMAIL_INDISPONIVEL");
        }
    }

    [HttpPost("verificacoes")]
    public async Task<IActionResult> Verificar(TokenDeCadastro dados, CancellationToken cancelamento)
    {
        var verificacao = await cadastro.VerificarAsync(dados.Token, cancelamento);
        if (verificacao is null)
            return Problema(400, "Link inválido ou expirado. Solicite um novo e-mail.", "REGISTRO_TOKEN_INVALIDO");

        var opcoes = OpcoesDoCookie();
        opcoes.Expires = new DateTimeOffset(verificacao.ExpiraEm, TimeSpan.Zero);
        Response.Cookies.Append(CookieCadastro, verificacao.Autorizacao, opcoes);
        return Ok(new { verificacao.Email, verificacao.ExpiraEm });
    }

    [HttpPost("conclusoes")]
    public async Task<IActionResult> Concluir(DadosConclusao dados, CancellationToken cancelamento)
    {
        if (!Request.Cookies.TryGetValue(CookieCadastro, out var autorizacao))
            return Problema(401, "Verifique seu e-mail para continuar.", "REGISTRO_VERIFICACAO_NECESSARIA");

        if (dados.Nome.Trim().Length < 2)
            ModelState.AddModelError("nome", "Informe um nome com 2 a 120 caracteres.");
        var telefone = TelefoneInternacional.DeNumeroNacional(dados.Telefone.PaisIso, dados.Telefone.NumeroNacional);
        if (telefone is null)
            ModelState.AddModelError("telefone", "Informe um telefone válido para o país selecionado.");
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var resultado = await cadastro.ConcluirAsync(autorizacao, dados, telefone!, cancelamento);
        if (resultado is null)
            return Problema(401, "A verificação expirou. Solicite um novo link.", "REGISTRO_VERIFICACAO_NECESSARIA");
        if (!resultado.Succeeded)
        {
            if (resultado.Errors.Any(erro => erro.Code is "DuplicateEmail" or "DuplicateUserName"))
                return Problema(409, "Não foi possível concluir este cadastro.", "REGISTRO_CONFLITO");

            ModelState.AddModelError("senha", "Use pelo menos 8 caracteres com maiúscula, minúscula, número e símbolo.");
            return ValidationProblem(ModelState);
        }

        Response.Cookies.Delete(CookieCadastro, OpcoesDoCookie());
        return StatusCode(201);
    }

    private ObjectResult Problema(int status, string titulo, string codigo) =>
        Problem(title: titulo, statusCode: status,
            extensions: new Dictionary<string, object?> { ["codigo"] = codigo });

    private CookieOptions OpcoesDoCookie() => new()
    {
        HttpOnly = true, Secure = Request.IsHttps || !(ambiente.IsDevelopment() || configuracao.GetValue<bool>("Demonstracao")),
        SameSite = SameSiteMode.Strict, Path = "/api/cadastro"
    };
}

public sealed record SolicitacaoDeCadastro([Required, EmailAddress, MaxLength(254)] string Email);
public sealed record TokenDeCadastro([Required, MaxLength(100)] string Token);
public sealed record DadosConclusao([Required, MaxLength(120)] string Nome,
    [Required, MaxLength(256)] string Senha, [Required] TelefoneDeCadastro Telefone);
public sealed record TelefoneDeCadastro([Required, StringLength(2, MinimumLength = 2)] string PaisIso,
    [Required, MaxLength(15)] string NumeroNacional);

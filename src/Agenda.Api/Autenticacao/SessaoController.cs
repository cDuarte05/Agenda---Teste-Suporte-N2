using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Autenticacao;

[ApiController]
[Route("api/sessao")]
public sealed class SessaoController(SignInManager<IdentityUser> sessao, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("token")]
    [ResponseCache(NoStore = true)]
    public IActionResult Token() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("entrar")]
    public async Task<IActionResult> Entrar(DadosDeAcesso dados)
    {
        var resultado = await sessao.PasswordSignInAsync(dados.Email.Trim(), dados.Senha,
            isPersistent: false, lockoutOnFailure: true);
        return resultado.Succeeded ? NoContent() : Unauthorized();
    }

    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await sessao.SignOutAsync();
        return NoContent();
    }
}

public sealed record DadosDeAcesso([Required, MaxLength(254)] string Email, [Required, MaxLength(256)] string Senha);

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Autenticacao;

[ApiController]
[Route("api/sessao")]
[ResponseCache(NoStore = true)]
public sealed class SessaoController(SignInManager<IdentityUser> autenticacao, UserManager<IdentityUser> usuarios,
    SessaoJwt sessao, IAntiforgery antiforgery) : ControllerBase
{
    [HttpGet("token")]
    public IActionResult Token() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [HttpPost("entrar")]
    public async Task<IActionResult> Entrar(DadosDeAcesso dados)
    {
        var usuario = await Autenticar(dados);
        if (usuario is null) return Unauthorized();

        await sessao.RevogarAsync(usuarios, User);
        var token = await sessao.EmitirAsync(usuarios, usuario, HttpContext);
        sessao.EscreverCookie(HttpContext, token);
        return NoContent();
    }

    [HttpPost("bearer")]
    public async Task<IActionResult> Bearer(DadosDeAcesso dados)
    {
        var usuario = await Autenticar(dados);
        return usuario is null ? Unauthorized() :
            Ok(new { access_token = await sessao.EmitirAsync(usuarios, usuario, HttpContext), token_type = "Bearer", expires_in = 1800 });
    }

    [Authorize, HttpPost("renovar")]
    public async Task<IActionResult> Renovar()
    {
        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null) return Unauthorized();
        var token = await sessao.RenovarAsync(usuarios, usuario, HttpContext);
        if (token is null) return Unauthorized();
        if (Request.Headers.ContainsKey("Authorization"))
            return Ok(new { access_token = token, token_type = "Bearer", expires_in = 1800 });
        sessao.EscreverCookie(HttpContext, token);
        return NoContent();
    }

    [HttpPost("sair")]
    public async Task<IActionResult> Sair()
    {
        await sessao.RevogarAsync(usuarios, User);
        Response.Cookies.Delete(SessaoJwt.Cookie, new CookieOptions { Path = "/", SameSite = SameSiteMode.Strict });
        return NoContent();
    }

    private async Task<IdentityUser?> Autenticar(DadosDeAcesso dados)
    {
        var usuario = await usuarios.FindByEmailAsync(dados.Email.Trim());
        if (usuario is null) return null;
        return (await autenticacao.CheckPasswordSignInAsync(usuario, dados.Senha, lockoutOnFailure: true)).Succeeded
            ? usuario : null;
    }
}

public sealed record DadosDeAcesso([Required, MaxLength(254)] string Email, [Required, MaxLength(256)] string Senha);

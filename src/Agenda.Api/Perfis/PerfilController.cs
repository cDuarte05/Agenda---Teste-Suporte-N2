using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Agenda.Api.Autenticacao;
using Agenda.Api.Contatos;
using Agenda.Api.Infraestrutura;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Perfis;

[Authorize, ApiController, Route("api/perfil")]
[ResponseCache(NoStore = true)]
public sealed class PerfilController(BancoDaAgenda banco, UserManager<IdentityUser> usuarios,
    SessaoJwt sessao, ConsultasDePerfil consultas) : ControllerBase
{
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Obter(CancellationToken cancelamento)
    {
        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null) return Unauthorized();

        var perfil = await consultas.Consultar(UsuarioId, cancelamento);
        return Ok(new
        {
            nome = perfil?.Nome ?? usuario.Email?.Split('@')[0],
            email = usuario.Email,
            telefone = usuario.PhoneNumber is string telefone ? "+" + telefone : "",
            paisTelefone = perfil?.PaisTelefone ?? "BR",
            avatarId = await IdDaMidia("avatar", cancelamento)
        });
    }

    [HttpPut]
    public async Task<IActionResult> Atualizar(DadosDePerfil dados, CancellationToken cancelamento)
    {
        var telefone = TelefoneInternacional.DeNumeroNacional(dados.PaisTelefone, dados.NumeroNacional);
        if (dados.Nome.Trim().Length < 2) ModelState.AddModelError("nome", "Informe pelo menos dois caracteres.");
        if (telefone is null) ModelState.AddModelError("telefone", "Informe um telefone válido para o país.");
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null) return Unauthorized();

        var perfil = await ObterOuCriarPerfil(usuario, cancelamento);
        perfil.Nome = dados.Nome.Trim();
        perfil.PaisTelefone = telefone!.Pais;
        if (usuario.PhoneNumber != telefone.Digitos)
        {
            usuario.PhoneNumber = telefone.Digitos;
            usuario.PhoneNumberConfirmed = false;
        }
        var resultado = await usuarios.UpdateAsync(usuario);
        if (!resultado.Succeeded) return Problem(title: "Não foi possível salvar o perfil.", statusCode: 409);
        await transacao.CommitAsync(cancelamento);
        return NoContent();
    }

    [HttpPut("senha")]
    public async Task<IActionResult> AlterarSenha(DadosDeSenha dados)
    {
        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null) return Unauthorized();
        var resultado = await usuarios.ChangePasswordAsync(usuario, dados.Atual, dados.Nova);
        if (!resultado.Succeeded)
        {
            if (resultado.Errors.Any(erro => erro.Code == "PasswordMismatch"))
                ModelState.AddModelError("atual", "A senha atual está incorreta.");
            else
                ModelState.AddModelError("nova", "Use pelo menos 8 caracteres com maiúscula, minúscula, número e símbolo.");
            return ValidationProblem(ModelState);
        }

        await sessao.RevogarAsync(usuarios, User);
        if (Request.Cookies.ContainsKey(SessaoJwt.Cookie))
            sessao.EscreverCookie(HttpContext, await sessao.EmitirAsync(usuarios, usuario, HttpContext));
        return NoContent();
    }

    [HttpGet("preferencias")]
    public async Task<IActionResult> Preferencias(CancellationToken cancelamento)
    {
        var perfil = await consultas.Consultar(UsuarioId, cancelamento);
        var imagem = await IdDaMidia("papel", cancelamento);
        var papel = perfil?.PapelDeParede switch
        {
            "personalizado" when imagem is not null => "personalizado",
            "aurora" or "areia" or "trama" => perfil.PapelDeParede,
            _ => "padrao"
        };
        return Ok(new { tema = perfil?.Tema == "escuro" ? "escuro" : "claro", papelDeParede = papel, papelDeParedeId = imagem });
    }

    [HttpPut("preferencias")]
    public async Task<IActionResult> SalvarPreferencias(DadosDePreferencias dados, CancellationToken cancelamento)
    {
        if (dados.Tema is not ("claro" or "escuro") ||
            dados.PapelDeParede is not ("padrao" or "aurora" or "areia" or "trama" or "personalizado"))
            return Problem(title: "Escolha um tema e um papel de parede disponíveis.", statusCode: 400);

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var usuario = await usuarios.GetUserAsync(User);
        if (usuario is null) return Unauthorized();
        if (dados.PapelDeParede == "personalizado" && await IdDaMidia("papel", cancelamento) is null)
            return Problem(title: "Envie uma imagem para usar um fundo personalizado.", statusCode: 400);

        var perfil = await ObterOuCriarPerfil(usuario, cancelamento);
        perfil.Tema = dados.Tema;
        perfil.PapelDeParede = dados.PapelDeParede;
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return NoContent();
    }

    private Task<Guid?> IdDaMidia(string finalidade, CancellationToken cancelamento) =>
        consultas.IdDaMidia(UsuarioId, finalidade, cancelamento);

    private async Task<PerfilDaAgenda> ObterOuCriarPerfil(IdentityUser usuario, CancellationToken cancelamento)
    {
        var perfil = await banco.PerfisDaAgenda.FindAsync([usuario.Id], cancelamento);
        if (perfil is not null) return perfil;
        perfil = new PerfilDaAgenda { UsuarioId = usuario.Id, Nome = usuario.Email?.Split('@')[0] ?? "Usuário", PaisTelefone = "BR" };
        banco.PerfisDaAgenda.Add(perfil);
        return perfil;
    }
}

public sealed record DadosDePerfil([Required, MaxLength(120)] string Nome,
    [Required, StringLength(2, MinimumLength = 2)] string PaisTelefone, [Required, MaxLength(15)] string NumeroNacional);
public sealed record DadosDeSenha([Required, MaxLength(256)] string Atual, [Required, MaxLength(256)] string Nova);
public sealed record DadosDePreferencias([Required, MaxLength(16)] string Tema, [Required, MaxLength(16)] string PapelDeParede);

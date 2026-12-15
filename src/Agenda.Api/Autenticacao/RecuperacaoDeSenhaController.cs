using System.Security.Cryptography;
using System.Text;
using Agenda.Api.Infraestrutura;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Autenticacao;

[ApiController, AllowAnonymous, Route("api/recuperacao-senha")]
[ResponseCache(NoStore = true)]
public sealed class RecuperacaoDeSenhaController(BancoDaAgenda banco, UserManager<IdentityUser> usuarios,
    EntregaTransacional entrega, TimeProvider relogio, ILogger<RecuperacaoDeSenhaController> logger) : ControllerBase
{
    [HttpPost("solicitacoes"), EnableRateLimiting("solicitacoes-de-cadastro")]
    public async Task<IActionResult> Solicitar(SolicitacaoRecuperacao dados,
        [FromServices] IValidator<SolicitacaoRecuperacao> validador, CancellationToken cancelamento)
    {
        var validacao = await validador.ValidateAsync(dados, cancelamento);
        if (!validacao.IsValid) return BadRequest(new ValidationProblemDetails(validacao.ToDictionary()));
        var usuario = await usuarios.FindByEmailAsync(dados.Email.Trim());
        if (usuario is { EmailConfirmed: true, Email.Length: > 0 })
        {
            var agora = relogio.GetUtcNow().UtcDateTime;
            if (!await banco.Recuperacoes.AnyAsync(item => item.UsuarioId == usuario.Id &&
                    item.ExpiraEm > agora.AddMinutes(14), cancelamento))
            {
                var token = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
                var registro = new RecuperacaoPendente
                {
                    Hash = Hash(token), UsuarioId = usuario.Id, Carimbo = usuario.SecurityStamp!,
                    ExpiraEm = agora.AddMinutes(15)
                };
                banco.Recuperacoes.Add(registro);
                if (entrega.UsaFila)
                    entrega.Enfileirar(usuario.Email, token, "recuperacao", registro.ExpiraEm);
                await banco.SaveChangesAsync(cancelamento);
                if (!entrega.UsaFila)
                {
                    try { await entrega.Enviar(usuario.Email, token, "recuperacao", cancelamento); }
                    catch (FalhaNoEnvioDeEmail)
                    {
                        logger.LogWarning("Falha no envio de recuperação, traceId {TraceId}", HttpContext.TraceIdentifier);
                    }
                }
            }
        }

        return Accepted(new { mensagem = "Se o endereço estiver cadastrado, você receberá as instruções para redefinir sua senha." });
    }

    [HttpPost("validacoes")]
    public async Task<IActionResult> Validar(ValidacaoRecuperacao dados,
        [FromServices] IValidator<ValidacaoRecuperacao> validador, CancellationToken cancelamento)
    {
        if (!(await validador.ValidateAsync(dados, cancelamento)).IsValid) return LinkInvalido();
        var registro = await Encontrar(dados.Token, cancelamento);
        var usuario = registro is null ? null : await usuarios.FindByIdAsync(registro.UsuarioId);
        return usuario is null || registro?.Carimbo != usuario.SecurityStamp ? LinkInvalido() :
            Ok(new { expiraEm = registro!.ExpiraEm });
    }

    [HttpPost("redefinicoes")]
    public async Task<IActionResult> Redefinir(RedefinicaoRecuperacao dados,
        [FromServices] IValidator<RedefinicaoRecuperacao> validador, CancellationToken cancelamento)
    {
        var validacao = await validador.ValidateAsync(dados, cancelamento);
        if (!validacao.IsValid) return BadRequest(new ValidationProblemDetails(validacao.ToDictionary()));
        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var registro = await Encontrar(dados.Token, cancelamento);
        var usuario = registro is null ? null : await usuarios.FindByIdAsync(registro.UsuarioId);
        if (usuario is null || registro?.Carimbo != usuario.SecurityStamp) return LinkInvalido();

        var afetados = await banco.Recuperacoes.Where(item => item.Hash == registro!.Hash && !item.Consumido)
            .ExecuteUpdateAsync(definir => definir.SetProperty(item => item.Consumido, true), cancelamento);
        if (afetados != 1) return LinkInvalido();

        var tokenIdentity = await usuarios.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await usuarios.ResetPasswordAsync(usuario, tokenIdentity, dados.NovaSenha);
        if (!resultado.Succeeded)
        {
            ModelState.AddModelError("novaSenha", "Use pelo menos 8 caracteres com maiúscula, minúscula, número e símbolo.");
            return ValidationProblem(ModelState);
        }

        await transacao.CommitAsync(cancelamento);
        return NoContent();
    }

    private Task<RecuperacaoPendente?> Encontrar(string token, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var hash = Hash(token);
        return banco.Recuperacoes.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Hash == hash && !item.Consumido && item.ExpiraEm > agora, cancelamento);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

    private ObjectResult LinkInvalido() => Problem(title: "Link inválido ou expirado. Solicite uma nova recuperação.",
        statusCode: 400, extensions: new Dictionary<string, object?> { ["codigo"] = "RECUPERACAO_TOKEN_INVALIDO" });
}

public sealed record SolicitacaoRecuperacao(string Email);
public sealed record ValidacaoRecuperacao(string Token);
public sealed record RedefinicaoRecuperacao(string Token, string NovaSenha, string ConfirmarSenha);

public sealed class ValidarSolicitacaoRecuperacao : AbstractValidator<SolicitacaoRecuperacao>
{
    public ValidarSolicitacaoRecuperacao() => RuleFor(dados => dados.Email).NotEmpty().MaximumLength(254).EmailAddress();
}

public sealed class ValidarTokenRecuperacao : AbstractValidator<ValidacaoRecuperacao>
{
    public ValidarTokenRecuperacao() => RuleFor(dados => dados.Token).NotEmpty().Matches("^[A-Za-z0-9_-]{43}$");
}

public sealed class ValidarRedefinicaoRecuperacao : AbstractValidator<RedefinicaoRecuperacao>
{
    public ValidarRedefinicaoRecuperacao()
    {
        RuleFor(dados => dados.Token).NotEmpty().Matches("^[A-Za-z0-9_-]{43}$");
        RuleFor(dados => dados.NovaSenha).NotEmpty().Length(8, 256);
        RuleFor(dados => dados.ConfirmarSenha).NotEmpty().Equal(dados => dados.NovaSenha)
            .WithMessage("As senhas informadas não conferem.");
    }
}

public sealed class RecuperacaoPendente
{
    public string Hash { get; set; } = "";
    public string UsuarioId { get; set; } = "";
    public string Carimbo { get; set; } = "";
    public DateTime ExpiraEm { get; set; }
    public bool Consumido { get; set; }
}

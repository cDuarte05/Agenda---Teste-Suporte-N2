using System.ComponentModel.DataAnnotations;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Agenda.Api.Autenticacao;

[ApiController, AllowAnonymous, Route("api/recuperacao-senha")]
[ResponseCache(NoStore = true)]
public sealed class RecuperacaoDeSenhaController(
    UserManager<IdentityUser> usuarios,
    IDataProtectionProvider protecao,
    IOptions<ConfiguracaoDeEmail> configuracaoEmail,
    IHttpClientFactory httpFactory,
    ILogger<RecuperacaoDeSenhaController> logger) : ControllerBase
{
    private const string Proposito = "Agenda.RecuperacaoSenha.v1";

    [HttpPost("solicitacoes"), EnableRateLimiting("solicitacoes-de-cadastro")]
    public async Task<IActionResult> Solicitar(SolicitacaoRecuperacao dados, CancellationToken cancelamento)
    {
        var email = dados.Email.Trim();
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null || !usuario.EmailConfirmed || string.IsNullOrWhiteSpace(usuario.Email))
        {
            return Accepted(new
            {
                mensagem = "Se o endereço estiver cadastrado, você receberá as instruções para redefinir sua senha."
            });
        }

        var protetor = protecao.CreateProtector(Proposito).ToTimeLimitedDataProtector();
        var carga = $"{usuario.Id}\n{usuario.SecurityStamp ?? ""}";
        var token = protetor.Protect(carga, TimeSpan.FromMinutes(30));

        try
        {
            await EnviarEmailAsync(usuario.Email, token, cancelamento);
        }
        catch (FalhaNoEnvioDeEmail)
        {
            logger.LogWarning("Transporte de e-mail indisponível na recuperação de senha, traceId {TraceId}",
                HttpContext.TraceIdentifier);
            return Problema(503, "O envio de e-mail está indisponível. Tente novamente.", "EMAIL_INDISPONIVEL");
        }

        return Accepted(new
        {
            mensagem = "Se o endereço estiver cadastrado, você receberá as instruções para redefinir sua senha."
        });
    }

    [HttpPost("validacoes")]
    public async Task<IActionResult> Validar(ValidacaoRecuperacao dados)
    {
        var leitura = await LerTokenAsync(dados.Token);
        if (leitura is null)
            return Problema(400, "Link inválido ou expirado. Solicite uma nova recuperação.", "RECUPERACAO_TOKEN_INVALIDO");

        var (usuario, expiraEm) = leitura.Value;
        return Ok(new
        {
            emailMascarado = MascararEmail(usuario.Email ?? ""),
            expiraEm
        });
    }

    [HttpPost("redefinicoes")]
    public async Task<IActionResult> Redefinir(RedefinicaoRecuperacao dados)
    {
        var leitura = await LerTokenAsync(dados.Token);
        if (leitura is null)
            return Problema(400, "Link inválido ou expirado. Solicite uma nova recuperação.", "RECUPERACAO_TOKEN_INVALIDO");

        var (usuario, _) = leitura.Value;
        foreach (var validador in usuarios.PasswordValidators)
        {
            var validacao = await validador.ValidateAsync(usuarios, usuario, dados.NovaSenha);
            if (!validacao.Succeeded)
            {
                ModelState.AddModelError("novaSenha",
                    "Use pelo menos 8 caracteres com maiúscula, minúscula, número e símbolo.");
                return ValidationProblem(ModelState);
            }
        }

        usuario.PasswordHash = usuarios.PasswordHasher.HashPassword(usuario, dados.NovaSenha);
        var resultado = await usuarios.UpdateSecurityStampAsync(usuario);
        if (!resultado.Succeeded)
            return Problema(400, "Não foi possível redefinir a senha.", "RECUPERACAO_FALHA");

        return Ok(new { mensagem = "Senha redefinida com sucesso." });
    }

    private async Task<(IdentityUser Usuario, DateTime ExpiraEm)?> LerTokenAsync(string token)
    {
        try
        {
            var protetor = protecao.CreateProtector(Proposito).ToTimeLimitedDataProtector();
            var carga = protetor.Unprotect(token.Trim(), out var expiracao);
            var partes = carga.Split('\n', 2);
            if (partes.Length != 2) return null;

            var usuario = await usuarios.FindByIdAsync(partes[0]);
            if (usuario is null || (usuario.SecurityStamp ?? "") != partes[1]) return null;

            return (usuario, expiracao.UtcDateTime);
        }
        catch
        {
            return null;
        }
    }

    private async Task EnviarEmailAsync(string destinatario, string token, CancellationToken cancelamento)
    {
        var opcoes = configuracaoEmail.Value;
        var origem = opcoes.OrigemPublica.TrimEnd('/');
        var link = $"{origem}/?recuperar=redefinir#token={Uri.EscapeDataString(token)}";
        const string assunto = "Redefinir senha da Agenda telefônica";
        var corpo = $"Recebemos uma solicitação para redefinir sua senha:\n\n{link}\n\nO link vale por 30 minutos. Você também pode colar este código:\n{token}";

        if (opcoes.Transporte == "brevo")
        {
            var cliente = httpFactory.CreateClient();
            using var pedido = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
            {
                Content = JsonContent.Create(new
                {
                    sender = new { name = "Agenda telefônica", email = MailboxAddress.Parse(opcoes.Remetente).Address },
                    to = new[] { new { email = destinatario } },
                    subject = assunto,
                    textContent = corpo
                })
            };
            pedido.Headers.Add("api-key", opcoes.ChaveBrevo);
            using var resposta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelamento);
            if (!resposta.IsSuccessStatusCode) throw new FalhaNoEnvioDeEmail();
            return;
        }

        if (opcoes.Transporte == "resend")
        {
            var cliente = httpFactory.CreateClient();
            using var pedido = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails")
            {
                Content = JsonContent.Create(new
                {
                    from = opcoes.Remetente,
                    to = new[] { destinatario },
                    subject = assunto,
                    text = corpo
                })
            };
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", opcoes.ChaveResend);
            using var resposta = await cliente.SendAsync(pedido, HttpCompletionOption.ResponseHeadersRead, cancelamento);
            if (!resposta.IsSuccessStatusCode) throw new FalhaNoEnvioDeEmail();
            return;
        }

        if (string.IsNullOrWhiteSpace(opcoes.Servidor)) throw new FalhaNoEnvioDeEmail();

        using var mensagem = new MimeMessage
        {
            Subject = assunto,
            Body = new TextPart("plain") { Text = corpo }
        };
        mensagem.From.Add(MailboxAddress.Parse(opcoes.Remetente));
        mensagem.To.Add(new MailboxAddress("", destinatario));

        using var smtp = new SmtpClient();
        using var prazo = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        prazo.CancelAfter(TimeSpan.FromSeconds(12));
        try
        {
            await smtp.ConnectAsync(opcoes.Servidor, opcoes.Porta, opcoes.Seguranca ??
                SecureSocketOptions.StartTls, prazo.Token);
            if (!string.IsNullOrWhiteSpace(opcoes.Usuario))
                await smtp.AuthenticateAsync(opcoes.Usuario, opcoes.Senha ?? "", prazo.Token);
            await smtp.SendAsync(new MailKit.SendRequest(mensagem), prazo.Token);
        }
        catch (Exception erro) when (erro is SmtpCommandException or SmtpProtocolException or IOException
            or System.Net.Sockets.SocketException or MailKit.Security.AuthenticationException or SslHandshakeException ||
            erro is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            throw new FalhaNoEnvioDeEmail();
        }
    }

    private ObjectResult Problema(int status, string titulo, string codigo) =>
        Problem(title: titulo, statusCode: status,
            extensions: new Dictionary<string, object?> { ["codigo"] = codigo });

    private static string MascararEmail(string email)
    {
        var partes = email.Split('@');
        if (partes.Length != 2) return "***";
        var local = partes[0];
        var visivel = local.Length <= 2 ? local[..1] : local[..2];
        return $"{visivel}***@{partes[1]}";
    }
}

public sealed record SolicitacaoRecuperacao([Required, EmailAddress, MaxLength(254)] string Email);
public sealed record ValidacaoRecuperacao([Required, MaxLength(1024)] string Token);
public sealed record RedefinicaoRecuperacao(
    [Required, MaxLength(1024)] string Token,
    [Required, MinLength(8), MaxLength(256)] string NovaSenha);

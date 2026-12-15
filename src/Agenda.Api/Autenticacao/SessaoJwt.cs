using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Agenda.Api.Infraestrutura;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace Agenda.Api.Autenticacao;

public sealed class SessaoJwt(IConfiguration configuracao, TimeProvider relogio)
{
    public const string Cookie = "Agenda.Acesso";
    internal const string Carimbo = "agenda_stamp";
    internal const string Identificador = "agenda_sessao";
    private const string Emissor = "agenda-api";
    private const string Audiencia = "agenda-clientes";
    private const string Provedor = "Agenda.Jwt";

    private readonly SymmetricSecurityKey chave = CriarChave(configuracao["JWT_CHAVE"]);

    private static SymmetricSecurityKey CriarChave(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor)) return new(RandomNumberGenerator.GetBytes(32));
        var bytes = Encoding.UTF8.GetBytes(valor);
        if (bytes.Length < 32) throw new InvalidOperationException("JWT_CHAVE requer no mínimo 32 bytes.");
        return new(bytes);
    }

    private static string ResumoDoCarimbo(IdentityUser usuario) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(usuario.SecurityStamp ?? "")));

    public void Configurar(JwtBearerOptions opcoes)
    {
        opcoes.MapInboundClaims = false;
        opcoes.TokenValidationParameters = new()
        {
            ValidIssuer = Emissor, ValidAudience = Audiencia, IssuerSigningKey = chave,
            ValidateIssuer = true, ValidateAudience = true, ValidateLifetime = true,
            ValidateIssuerSigningKey = true, ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ClockSkew = TimeSpan.Zero
        };
        opcoes.Events = new JwtBearerEvents
        {
            OnMessageReceived = contexto =>
            {
                if (!contexto.Request.Headers.ContainsKey("Authorization"))
                    contexto.Token = contexto.Request.Cookies[Cookie];
                return Task.CompletedTask;
            },
            OnTokenValidated = async contexto =>
            {
                var usuarios = contexto.HttpContext.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
                var principal = contexto.Principal!;
                var usuario = await usuarios.GetUserAsync(principal);
                var sessao = principal.FindFirstValue(Identificador);
                if (usuario is null || sessao is null ||
                    principal.FindFirstValue(Carimbo) != ResumoDoCarimbo(usuario) ||
                    await usuarios.GetAuthenticationTokenAsync(usuario, Provedor, sessao) is null)
                    contexto.Fail("Sessão inválida ou revogada.");
            }
        };
    }

    public async Task<string> EmitirAsync(UserManager<IdentityUser> usuarios, IdentityUser usuario, HttpContext contexto)
    {
        var sessao = Guid.NewGuid().ToString("N");
        var agora = relogio.GetUtcNow().UtcDateTime;
        var expira = agora.AddMinutes(30);
        var carimboDeTempo = agora.ToString("O", CultureInfo.InvariantCulture);
        var banco = contexto.RequestServices.GetRequiredService<BancoDaAgenda>();
        await banco.Set<IdentityUserToken<string>>()
            .Where(token => token.UserId == usuario.Id && token.LoginProvider == Provedor &&
                token.Value != null && token.Value.CompareTo(carimboDeTempo) <= 0)
            .ExecuteDeleteAsync(contexto.RequestAborted);
        var resultado = await usuarios.SetAuthenticationTokenAsync(usuario, Provedor, sessao,
            expira.ToString("O", CultureInfo.InvariantCulture));
        if (!resultado.Succeeded) throw new InvalidOperationException("Não foi possível iniciar a sessão.");
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, usuario.Id),
            new(Carimbo, ResumoDoCarimbo(usuario)),
            new(Identificador, sessao)
        ];
        var token = new JwtSecurityToken(Emissor, Audiencia, claims, agora, expira,
            new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void EscreverCookie(HttpContext contexto, string token)
    {
        var ambiente = contexto.RequestServices.GetRequiredService<IWebHostEnvironment>();
        contexto.Response.Cookies.Append(Cookie, token, new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/",
            Secure = contexto.Request.IsHttps || !(ambiente.IsDevelopment() || configuracao.GetValue<bool>("Demonstracao"))
        });
    }

    public async Task<string?> RenovarAsync(UserManager<IdentityUser> usuarios, IdentityUser usuario, HttpContext contexto)
    {
        var anterior = contexto.User.FindFirstValue(Identificador);
        if (anterior is null) return null;
        var banco = contexto.RequestServices.GetRequiredService<BancoDaAgenda>();
        await using var transacao = await banco.Database.BeginTransactionAsync(contexto.RequestAborted);
        var removidos = await banco.Set<IdentityUserToken<string>>()
            .Where(token => token.UserId == usuario.Id && token.LoginProvider == Provedor && token.Name == anterior)
            .ExecuteDeleteAsync(contexto.RequestAborted);
        if (removidos != 1) return null;
        var novo = await EmitirAsync(usuarios, usuario, contexto);
        await transacao.CommitAsync(contexto.RequestAborted);
        return novo;
    }

    public async Task RevogarAsync(UserManager<IdentityUser> usuarios, ClaimsPrincipal principal)
    {
        var sessao = principal.FindFirstValue(Identificador);
        var usuario = await usuarios.GetUserAsync(principal);
        if (usuario is not null && sessao is not null)
            await usuarios.RemoveAuthenticationTokenAsync(usuario, Provedor, sessao);
    }
}

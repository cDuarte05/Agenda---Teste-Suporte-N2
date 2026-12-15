using Agenda.Api.Ajuda;
using Agenda.Api.Contatos;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.OpenApi;
using Agenda.Api.Autenticacao;
using System.Threading.RateLimiting;
using Agenda.Api.Infraestrutura;
using Agenda.Api.Perfis;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var construtor = WebApplication.CreateBuilder(args);
construtor.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.Warning);
var demonstracao = construtor.Configuration.GetValue<bool>("Demonstracao");
var modoWorker = construtor.Configuration.GetValue<bool>("FilaEmail:Worker");
if (modoWorker) construtor.Services.AddHostedService<WorkerDeEmail>();
if (construtor.Configuration["FilaEmail:Chaves"] is { Length: > 0 } chaves)
    construtor.Services.AddDataProtection().SetApplicationName("Agenda")
        .PersistKeysToFileSystem(new DirectoryInfo(chaves));
var conexao = construtor.Configuration.GetConnectionString("Agenda") ?? "Data Source=agenda.db";

construtor.Services.AddControllersWithViews(opcoes =>
{
    opcoes.Filters.Add<ValidarAntiforgery>();
    opcoes.Filters.Add<ValidarContratos>();
});
construtor.Services.AddProblemDetails(opcoes => opcoes.CustomizeProblemDetails = contexto =>
    contexto.ProblemDetails.Extensions["traceId"] = contexto.HttpContext.TraceIdentifier);
construtor.Services.AddAntiforgery(opcoes => opcoes.HeaderName = "X-CSRF-TOKEN");
if (string.Equals(construtor.Configuration["Banco:Provedor"], "Postgres", StringComparison.OrdinalIgnoreCase))
{
    var conexaoPostgres = construtor.Configuration.GetConnectionString("Agenda") ??
        throw new InvalidOperationException("Configure ConnectionStrings__Agenda para usar PostgreSQL.");
    construtor.Services.AddDbContext<BancoDaAgenda, BancoPostgres>(opcoes =>
        BancoPostgres.Configurar(opcoes, conexaoPostgres));
}
else
{
    construtor.Services.AddDbContext<BancoDaAgenda>(opcoes => opcoes.UseSqlite(conexao));
}
construtor.Services.AddIdentity<IdentityUser, IdentityRole>(opcoes =>
{
    opcoes.Password.RequiredLength = 8;
    opcoes.User.RequireUniqueEmail = true;
    opcoes.SignIn.RequireConfirmedEmail = true;
})
    .AddEntityFrameworkStores<BancoDaAgenda>()
    .AddDefaultTokenProviders();
construtor.Services.ConfigureApplicationCookie(opcoes =>
{
    opcoes.Cookie.HttpOnly = true;
    opcoes.Cookie.SameSite = SameSiteMode.Strict;
    opcoes.Cookie.SecurePolicy = demonstracao || construtor.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    opcoes.Events.OnRedirectToLogin = contexto =>
    {
        contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };
    opcoes.Events.OnRedirectToAccessDenied = contexto =>
    {
        contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});
construtor.Services.AddSingleton<SessaoJwt>();
construtor.Services.AddAuthentication(opcoes =>
{
    opcoes.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    opcoes.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer();
construtor.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<SessaoJwt>((opcoes, sessao) => sessao.Configurar(opcoes));
construtor.Services.AddScoped<IValidator<DadosContato>, ValidadorDeContato>();
construtor.Services.AddScoped<IRepositorioDeContatos, RepositorioDeContatos>();
construtor.Services.AddScoped<ComandosDeContatos>();
construtor.Services.AddScoped<ConsultasDeContatos>();
construtor.Services.AddScoped<ConsultasDePerfil>();
construtor.Services.AddAutoMapper(opcoes =>
{
    if (construtor.Configuration["AUTOMAPPER_LICENCA"] is { Length: > 0 } licenca) opcoes.LicenseKey = licenca;
}, typeof(MapeamentoDeContatos));
construtor.Services.AddOptions<ConfiguracaoDeEmail>()
    .Configure(opcoes => ConfiguracaoDeEmail.AplicarAmbiente(
        construtor.Configuration.GetSection("Email").Get<ConfiguracaoDeEmail>() ?? new(),
        construtor.Configuration, opcoes))
    .Validate(opcoes => Uri.TryCreate(opcoes.OrigemPublica, UriKind.Absolute, out var origem) &&
        (origem.Scheme == "https" || origem.Scheme == "http" && origem.IsLoopback) &&
        MimeKit.MailboxAddress.TryParse(opcoes.Remetente, out _) &&
        (opcoes.Transporte == "brevo" && !string.IsNullOrWhiteSpace(opcoes.ChaveBrevo) ||
        opcoes.Transporte == "resend" && !string.IsNullOrWhiteSpace(opcoes.ChaveResend) ||
        opcoes.Transporte == "smtp" && opcoes.Porta is > 0 and <= 65535 &&
        (string.IsNullOrEmpty(opcoes.Usuario) || !string.IsNullOrEmpty(opcoes.Senha) &&
            opcoes.Seguranca is MailKit.Security.SecureSocketOptions.StartTls or MailKit.Security.SecureSocketOptions.SslOnConnect)),
        "Configure o transporte de e-mail, um remetente válido e APP_BASE_URL HTTPS ou localhost.")
    .ValidateOnStart();
construtor.Services.AddSingleton(TimeProvider.System);
construtor.Services.AddScoped<EnviadorSmtp>();
construtor.Services.AddHttpClient<EnviadorResend>(cliente => cliente.Timeout = TimeSpan.FromSeconds(12));
construtor.Services.AddHttpClient<EnviadorBrevo>(cliente => cliente.Timeout = TimeSpan.FromSeconds(12))
    .RedactLoggedHeaders(["api-key"]);
construtor.Services.AddScoped<IEnviadorDeEmail>(servicos =>
    servicos.GetRequiredService<Microsoft.Extensions.Options.IOptions<ConfiguracaoDeEmail>>().Value.Transporte switch
    {
        "brevo" => servicos.GetRequiredService<EnviadorBrevo>(),
        "resend" => servicos.GetRequiredService<EnviadorResend>(),
        _ => servicos.GetRequiredService<EnviadorSmtp>()
    });
construtor.Services.AddScoped<ServicoDeCadastro>();
construtor.Services.AddScoped<EntregaTransacional>();
construtor.Services.AddScoped<IValidator<SolicitacaoRecuperacao>, ValidarSolicitacaoRecuperacao>();
construtor.Services.AddScoped<IValidator<ValidacaoRecuperacao>, ValidarTokenRecuperacao>();
construtor.Services.AddScoped<IValidator<RedefinicaoRecuperacao>, ValidarRedefinicaoRecuperacao>();
construtor.Services.AddRateLimiter(opcoes =>
{
    opcoes.RejectionStatusCode = 429;
    opcoes.AddFixedWindowLimiter("ajuda", limite =>
    {
        limite.PermitLimit = 15;
        limite.Window = TimeSpan.FromMinutes(1);
    });
    opcoes.AddPolicy("solicitacoes-de-cadastro", contexto => RateLimitPartition.GetFixedWindowLimiter(
        contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(15) }));
});
construtor.Services.AddSingleton<BaseDeSuporte>();
construtor.Services.AddSingleton<IEmbeddingsDeSuporte, EmbeddingsGemini>();
construtor.Services.AddSingleton<IndiceSemantico>();
construtor.Services.AddSingleton<RecuperadorDeSuporte>();
construtor.Services.AddHttpClient("Gemini", cliente => cliente.Timeout = TimeSpan.FromSeconds(3))
    .RedactLoggedHeaders(["x-goog-api-key"]);
construtor.Services.AddHttpClient<SintetizadorGroq>(cliente => cliente.Timeout = TimeSpan.FromSeconds(8))
    .RedactLoggedHeaders(["Authorization"]);
construtor.Services.AddSwaggerGen(opcoes =>
{
    opcoes.OperationFilter<DocumentarSeguranca>();
    opcoes.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT",
        Description = "Obtenha um token em POST /api/sessao/bearer."
    });
    opcoes.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
    });
});

var aplicacao = construtor.Build();
aplicacao.UseExceptionHandler();
aplicacao.UseDefaultFiles();
aplicacao.UseStaticFiles();
if (aplicacao.Environment.IsDevelopment() || demonstracao)
{
    aplicacao.UseSwagger();
    aplicacao.UseSwaggerUI(opcoes => opcoes.UseRequestInterceptor(
        """
        async (requisicao) => {
            const url = new URL(requisicao.url, window.location.href);
            const metodosDeEscrita = ["POST", "PUT", "DELETE", "PATCH"];
            if (url.origin === window.location.origin && metodosDeEscrita.includes(requisicao.method.toUpperCase())) {
                const resposta = await fetch("/api/sessao/token");
                if (!resposta.ok) throw new Error("Não foi possível obter o token antiforgery.");
                const { token } = await resposta.json();
                requisicao.headers["X-CSRF-TOKEN"] = token;
            }
            return requisicao;
        }
        """));
}
aplicacao.UseAuthentication();
aplicacao.UseAuthorization();
aplicacao.UseRateLimiter();
aplicacao.MapControllers();
aplicacao.MapGet("/reset-password", (HttpContext contexto, IWebHostEnvironment ambiente) =>
{
    contexto.Response.Headers["Referrer-Policy"] = "no-referrer";
    contexto.Response.Headers.CacheControl = "no-store";
    return Results.File(Path.Combine(ambiente.WebRootPath ?? Path.Combine(ambiente.ContentRootPath, "wwwroot"), "index.html"), "text/html");
});
aplicacao.MapGet("/health/live", () => Results.Ok());
aplicacao.MapGet("/health/ready", async (BancoDaAgenda banco, CancellationToken cancelamento) =>
    await banco.Database.CanConnectAsync(cancelamento) ? Results.Ok() : Results.StatusCode(503));

if (!modoWorker)
await using (var escopo = aplicacao.Services.CreateAsyncScope())
{
    var banco = escopo.ServiceProvider.GetRequiredService<BancoDaAgenda>();
    await banco.Database.MigrateAsync();
    if (demonstracao)
        await Demonstracao.PrepararAsync(escopo.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>(), banco);
}
aplicacao.Run();

public partial class Program;

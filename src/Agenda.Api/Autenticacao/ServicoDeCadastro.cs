using System.Security.Cryptography;
using System.Text;
using Agenda.Api.Contatos;
using Agenda.Api.Infraestrutura;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Autenticacao;

public sealed record VerificacaoDeCadastro(string Email, string Autorizacao, DateTime ExpiraEm);

public sealed class ServicoDeCadastro(BancoDaAgenda banco, UserManager<IdentityUser> usuarios,
    EntregaTransacional entrega, TimeProvider relogio)
{
    public async Task<bool> SolicitarAsync(string email, CancellationToken cancelamento)
    {
        email = email.Trim();
        var normalizado = usuarios.NormalizeEmail(email)!;
        var agora = relogio.GetUtcNow().UtcDateTime;

        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        await banco.RegistrosPendentes.Where(r => r.CriadoEm < agora.AddDays(-1))
            .ExecuteDeleteAsync(cancelamento);
        if (await banco.RegistrosPendentes.CountAsync(r => r.EmailNormalizado == normalizado &&
                r.CriadoEm > agora.AddMinutes(-15), cancelamento) >= 3)
            return false;

        var token = NovoToken();
        var registro = new RegistroPendente
        {
            Email = email, EmailNormalizado = normalizado, HashToken = Hash(token),
            CriadoEm = agora, ExpiraEm = agora.AddMinutes(30)
        };
        banco.RegistrosPendentes.Add(registro);
        await banco.SaveChangesAsync(cancelamento);
        var jaCadastrado = await usuarios.FindByEmailAsync(email) is not null;
        if (!jaCadastrado && entrega.UsaFila)
        {
            entrega.Enfileirar(email, token, "cadastro", registro.ExpiraEm, registro.Id);
            await banco.SaveChangesAsync(cancelamento);
        }

        await transacao.CommitAsync(cancelamento);
        if (jaCadastrado || entrega.UsaFila) return true;

        await entrega.Enviar(email, token, "cadastro", cancelamento);
        registro.Enviado = true;
        registro.ExpiraEm = relogio.GetUtcNow().UtcDateTime.AddMinutes(30);
        await banco.SaveChangesAsync(cancelamento);
        return true;
    }

    public async Task<VerificacaoDeCadastro?> VerificarAsync(string token, CancellationToken cancelamento)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var hash = Hash(token.Trim());
        var registro = await banco.RegistrosPendentes.AsNoTracking()
            .SingleOrDefaultAsync(r => r.HashToken == hash, cancelamento);
        if (registro is null) return null;

        var autorizacao = NovoToken();
        var prazo = agora.AddMinutes(10);
        var hashAutorizacao = Hash(autorizacao);
        var consumidos = await banco.RegistrosPendentes
            .Where(r => r.Id == registro.Id && r.Enviado && r.ExpiraEm > agora && r.HashAutorizacao == null &&
                !banco.RegistrosPendentes.Any(novo => novo.EmailNormalizado == r.EmailNormalizado &&
                    novo.Id > r.Id && novo.Enviado))
            .ExecuteUpdateAsync(alterar => alterar
                .SetProperty(r => r.HashAutorizacao, hashAutorizacao)
                .SetProperty(r => r.AutorizacaoExpiraEm, prazo), cancelamento);

        return consumidos == 1 ? new(registro.Email, autorizacao, prazo) : null;
    }

    public async Task<IdentityResult?> ConcluirAsync(string autorizacao, DadosConclusao dados,
        TelefoneNormalizado telefone, CancellationToken cancelamento)
    {
        var hash = Hash(autorizacao);
        var agora = relogio.GetUtcNow().UtcDateTime;
        await using var transacao = await banco.Database.BeginTransactionAsync(cancelamento);
        var registro = await banco.RegistrosPendentes.SingleOrDefaultAsync(r => r.HashAutorizacao == hash &&
            !r.Concluido && r.AutorizacaoExpiraEm > agora &&
            !banco.RegistrosPendentes.Any(novo => novo.EmailNormalizado == r.EmailNormalizado &&
                novo.Id > r.Id && novo.Enviado), cancelamento);
        if (registro is null) return null;

        var usuario = new IdentityUser
        {
            UserName = registro.Email, Email = registro.Email, EmailConfirmed = true,
            PhoneNumber = telefone.Digitos
        };
        var resultado = await usuarios.CreateAsync(usuario, dados.Senha);
        if (!resultado.Succeeded) return resultado;

        banco.PerfisDaAgenda.Add(new PerfilDaAgenda
        {
            UsuarioId = usuario.Id, Nome = dados.Nome.Trim(), PaisTelefone = telefone.Pais
        });
        banco.Contatos.AddRange(Demonstracao.CriarContatosDeExemplo(usuario.Id));
        registro.Concluido = true;
        await banco.SaveChangesAsync(cancelamento);
        await transacao.CommitAsync(cancelamento);
        return resultado;
    }

    private static string NovoToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

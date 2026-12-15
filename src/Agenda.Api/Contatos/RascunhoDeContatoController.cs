using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Agenda.Api.Contatos;

[ApiController, Authorize, Route("api/contatos/rascunhos")]
[ResponseCache(NoStore = true)]
public sealed partial class RascunhoDeContatoController : ControllerBase
{
    [HttpPost]
    public ActionResult<RascunhoDeContato> Extrair(FraseDeContato dados)
    {
        var frase = dados.Frase.Trim();
        var nome = Inicio().Replace(frase, "");
        var separador = Rotulo().Match(nome);
        nome = (separador.Success ? nome[..separador.Index] : nome).Trim(' ', ',', ';', '"');
        var email = Email().Match(frase);
        var buscaTelefone = email.Success ? frase.Remove(email.Index, email.Length) : frase;
        var telefone = Telefone().Match(buscaTelefone);

        if (!email.Success && !telefone.Success && !separador.Success)
            return BadRequest(new ProblemDetails
            {
                Title = "Escreva o nome e indique o telefone ou o e-mail na frase."
            });

        return new RascunhoDeContato(nome.Length <= 120 ? nome : "",
            email.Length <= 254 ? email.Value : "", telefone.Value.Trim());
    }

    [GeneratedRegex(@"^(?:(?:adicione|adicionar|cadastre|cadastrar|crie|criar|registre|registrar)\s+)?(?:(?:um\s+contato\s+(?:chamad[oa]\s+)?|contato\s+chamad[oa]\s+|chamad[oa]\s+))?", RegexOptions.IgnoreCase)]
    private static partial Regex Inicio();

    [GeneratedRegex(@"(?:\s+(?:com|e)\s+|\s*[,;:]\s*|\s+)(?:o\s+)?(?:n[uú]mero|telefone|celular|e-?mail)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Rotulo();

    [GeneratedRegex(@"[\w.!#$%&'*+/=?^`{|}~-]+@[\w-]+(?:\.[\w-]+)+")]
    private static partial Regex Email();

    [GeneratedRegex(@"\+?\(?[0-9](?:[0-9() .\-]{5,}[0-9])")]
    private static partial Regex Telefone();
}

public sealed record FraseDeContato([Required, StringLength(400)] string Frase);
public sealed record RascunhoDeContato(string Nome, string Email, string Telefone);

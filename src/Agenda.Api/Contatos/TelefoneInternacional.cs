using System.Text.RegularExpressions;
using PhoneNumbers;

namespace Agenda.Api.Contatos;

public sealed record TelefoneNormalizado(string Digitos, string Pais);

public static partial class TelefoneInternacional
{
    private static readonly PhoneNumberUtil Numeros = PhoneNumberUtil.GetInstance();

    [GeneratedRegex(@"^\+?[0-9() -]+$")]
    private static partial Regex FormatoAceito();

    public static string ApenasDigitos(string valor) => string.Concat(valor.Where(char.IsAsciiDigit));

    public static TelefoneNormalizado? DeNumeroNacional(string pais, string numero)
    {
        if (numero.Length is < 1 or > 15 || !numero.All(char.IsAsciiDigit)) return null;
        return Interpretar(numero, pais);
    }

    public static TelefoneNormalizado? DeContato(string? valor, string? pais)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > 32 || !FormatoAceito().IsMatch(valor.Trim()))
            return null;

        var texto = valor.Trim();
        var digitos = ApenasDigitos(texto);
        if (!string.IsNullOrWhiteSpace(pais))
            return Interpretar(texto.StartsWith('+') ? "+" + digitos : digitos, pais);

        if (texto.StartsWith('+') && !digitos.StartsWith("55", StringComparison.Ordinal)) return null;
        var nacional = texto.StartsWith('+') ? digitos[2..] : digitos;
        return nacional.Length is 10 or 11 && nacional[0] != '0' && nacional[1] != '0'
            ? new("55" + nacional, "BR") : null;
    }

    private static TelefoneNormalizado? Interpretar(string valor, string pais)
    {
        pais = pais.ToUpperInvariant();
        if (!Numeros.GetSupportedRegions().Contains(pais)) return null;
        try
        {
            var numero = Numeros.Parse(valor, pais);
            if (!Numeros.IsValidNumberForRegion(numero, pais)) return null;
            var digitos = Numeros.Format(numero, PhoneNumberFormat.E164)[1..];
            return digitos.Length <= 15 ? new(digitos, pais) : null;
        }
        catch (NumberParseException)
        {
            return null;
        }
    }
}

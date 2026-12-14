using System.Text.RegularExpressions;
using FluentValidation;

namespace Agenda.Api.Contatos;

public sealed class ValidadorDeContato : AbstractValidator<DadosContato>
{
    public ValidadorDeContato()
    {
        RuleFor(dados => (dados.Nome ?? "").Trim()).NotEmpty().Length(2, 120)
            .OverridePropertyName("nome").WithMessage("Informe um nome com 2 a 120 caracteres.");
        RuleFor(dados => (dados.Email ?? "").Trim()).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Informe o e-mail.")
            .MaximumLength(254).WithMessage("O e-mail deve ter até 254 caracteres.")
            .EmailAddress().WithMessage("Informe um e-mail válido.")
            .OverridePropertyName("email");
        RuleFor(dados => dados.Telefone).Must(TelefoneBrasileiro.Valido)
            .WithMessage("Informe um telefone brasileiro com DDD e 8 ou 9 dígitos locais.")
            .OverridePropertyName("telefone");
    }
}

internal static partial class TelefoneBrasileiro
{
    [GeneratedRegex(@"^(?:\+55 *)?[0-9() -]+$")]
    private static partial Regex Formato();

    internal static string Digitos(string valor) => string.Concat(valor.Where(char.IsAsciiDigit));

    internal static string NumeroNacional(string valor)
    {
        var digitos = Digitos(valor);
        return valor.TrimStart().StartsWith("+55", StringComparison.Ordinal) ? digitos[2..] : digitos;
    }

    internal static bool Valido(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > 32 || !Formato().IsMatch(valor.Trim()))
            return false;

        var numero = NumeroNacional(valor);
        return numero.Length is 10 or 11 && numero[0] != '0' && numero[1] != '0';
    }
}

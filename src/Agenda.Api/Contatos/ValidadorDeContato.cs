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
        RuleFor(dados => dados).Must(dados => TelefoneInternacional.DeContato(dados.Telefone, dados.PaisTelefone) is not null)
            .WithMessage("Informe um telefone válido para o país selecionado.")
            .OverridePropertyName("telefone");
    }
}

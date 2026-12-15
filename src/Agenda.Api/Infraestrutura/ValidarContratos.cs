using Agenda.Api.Ajuda;
using Agenda.Api.Autenticacao;
using Agenda.Api.Contatos;
using Agenda.Api.Perfis;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Agenda.Api.Infraestrutura;

public sealed class ValidarContratos : IAsyncActionFilter
{
    private static readonly IReadOnlyDictionary<Type, IValidator> Validadores = Criar();

    public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate executar)
    {
        foreach (var argumento in contexto.ActionArguments.Values)
        {
            if (argumento is null || !Validadores.TryGetValue(argumento.GetType(), out var validador)) continue;
            var resultado = await validador.ValidateAsync(new ValidationContext<object>(argumento),
                contexto.HttpContext.RequestAborted);
            foreach (var falha in resultado.Errors)
                contexto.ModelState.AddModelError(falha.PropertyName, falha.ErrorMessage);
        }

        if (!contexto.ModelState.IsValid && contexto.Controller is ControllerBase controller)
            contexto.Result = controller.ValidationProblem(contexto.ModelState);
        else
            await executar();
    }

    private static IReadOnlyDictionary<Type, IValidator> Criar()
    {
        var regras = new Dictionary<Type, IValidator>();
        void Registrar<T>(Action<InlineValidator<T>> configurar)
        {
            var validador = new InlineValidator<T>();
            configurar(validador);
            regras.Add(typeof(T), validador);
        }

        Registrar<DadosDeAcesso>(v =>
        {
            v.RuleFor(d => d.Email).NotEmpty().MaximumLength(254).EmailAddress();
            v.RuleFor(d => d.Senha).NotEmpty().MaximumLength(256);
        });
        Registrar<SolicitacaoDeCadastro>(v => v.RuleFor(d => d.Email).NotEmpty().MaximumLength(254).EmailAddress());
        Registrar<TokenDeCadastro>(v => v.RuleFor(d => d.Token).NotEmpty().MaximumLength(100));
        Registrar<DadosConclusao>(v =>
        {
            v.RuleFor(d => d.Nome).NotEmpty().MaximumLength(120);
            v.RuleFor(d => d.Senha).NotEmpty().MaximumLength(256);
            v.RuleFor(d => d.Telefone).NotNull().ChildRules(t =>
            {
                t.RuleFor(d => d.PaisIso).NotEmpty().Length(2);
                t.RuleFor(d => d.NumeroNacional).NotEmpty().MaximumLength(15);
            });
        });
        Registrar<DadosDePerfil>(v =>
        {
            v.RuleFor(d => d.Nome).NotEmpty().MaximumLength(120);
            v.RuleFor(d => d.PaisTelefone).NotEmpty().Length(2);
            v.RuleFor(d => d.NumeroNacional).NotEmpty().MaximumLength(15);
        });
        Registrar<DadosDeSenha>(v =>
        {
            v.RuleFor(d => d.Atual).NotEmpty().MaximumLength(256);
            v.RuleFor(d => d.Nova).NotEmpty().MaximumLength(256);
        });
        Registrar<DadosDePreferencias>(v =>
        {
            v.RuleFor(d => d.Tema).Must(tema => tema is "claro" or "escuro").WithMessage("Escolha um tema válido.");
            v.RuleFor(d => d.PapelDeParede).Must(papel => papel is "padrao" or "aurora" or "areia" or "trama" or "personalizado")
                .WithMessage("Escolha um papel de parede válido.");
        });
        Registrar<ConsultaDeAjuda>(v => v.RuleFor(d => d.Pergunta).NotEmpty().Length(3, 300));
        Registrar<FraseDeContato>(v => v.RuleFor(d => d.Frase).NotEmpty().MaximumLength(400));
        return regras;
    }
}

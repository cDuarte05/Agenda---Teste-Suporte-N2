using Agenda.Api.Contatos;
using FluentAssertions;
using Moq;

namespace Agenda.Testes;

public sealed class ComandosDeContatosTeste
{
    [Fact]
    public async Task CriarNormalizaEGravaContatoNoProprietario()
    {
        var repositorio = new Mock<IRepositorioDeContatos>();
        Contato? criado = null;
        repositorio.Setup(item => item.Adicionar(It.IsAny<Contato>())).Callback<Contato>(contato => criado = contato);
        repositorio.Setup(item => item.SalvarAsync(default)).Returns(Task.CompletedTask);

        var resultado = await new ComandosDeContatos(repositorio.Object).CriarAsync("usuario-A",
            new DadosContato("  Ana Lima  ", " ANA@EXAMPLE.COM ", "(11) 98765-4321"), default);

        criado.Should().NotBeNull();
        criado!.ProprietarioId.Should().Be("usuario-A");
        resultado.Email.Should().Be("ana@example.com");
        resultado.Telefone.Should().Be("+5511987654321");
        repositorio.Verify(item => item.SalvarAsync(default), Times.Once);
    }
}

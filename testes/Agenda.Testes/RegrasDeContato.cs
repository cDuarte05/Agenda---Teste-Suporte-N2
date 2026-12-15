using Agenda.Api.Contatos;

namespace Agenda.Testes;

public sealed class RegrasDeContato
{
    [Theory]
    [InlineData("(11) 98765-4321", true)]
    [InlineData("+55 (11) 3456-7890", true)]
    [InlineData("111", false)]
    [InlineData("11 98765-4321 ramal 9", false)]
    [InlineData("00 98765-4321", false)]
    [InlineData(null, false)]
    public void ValidarTelefoneBrasileiro(string? telefone, bool valido)
    {
        var dados = new DadosContato("Ana Lima", "ana@example.com", telefone);
        Assert.Equal(valido, new ValidadorDeContato().Validate(dados).IsValid);
    }

    [Fact]
    public void ApararCamposAntesDeValidarEGravar()
    {
        var dados = new DadosContato("  Ana D’Ávila ", " ANA@EXAMPLE.COM ", "  (11) 98765-4321  ");
        Assert.True(new ValidadorDeContato().Validate(dados).IsValid);
        var contato = new Contato { ProprietarioId = "teste" };
        contato.Atualizar(dados);
        Assert.Equal("Ana D’Ávila", contato.Nome);
        Assert.Equal("ana@example.com", contato.Email);
        Assert.Equal("5511987654321", contato.Telefone);
        Assert.Equal("+5511987654321", contato.ParaDto().Telefone);
    }

    [Theory]
    [InlineData("PT", "+351912345678", "351912345678")]
    [InlineData("US", "+12025550123", "12025550123")]
    [InlineData("CA", "+12025550123", null)]
    [InlineData("BR", "+351912345678", null)]
    public void ConfrontarTelefoneComPaisSelecionado(string pais, string entrada, string? esperado)
    {
        Assert.Equal(esperado, TelefoneInternacional.DeContato(entrada, pais)?.Digitos);
    }
}

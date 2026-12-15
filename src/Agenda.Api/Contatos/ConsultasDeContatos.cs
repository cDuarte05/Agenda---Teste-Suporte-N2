using Agenda.Api.Infraestrutura;
using AutoMapper;
using Dapper;
using Microsoft.EntityFrameworkCore;

namespace Agenda.Api.Contatos;

public sealed class ConsultasDeContatos(BancoDaAgenda banco, IMapper mapeador)
{
    private string Projetar => $"""
        SELECT CAST(c."Id" AS text) AS Id, c."Nome" AS Nome, c."Email" AS Email,
               c."Telefone" AS Telefone, c."PaisTelefone" AS PaisTelefone,
               (SELECT CAST(m."Id" AS text) FROM {banco.Tabela("Midias")} m
                WHERE m."ContatoId" = c."Id" AND m."UsuarioId" = @Proprietario LIMIT 1) AS AvatarId
        FROM {banco.Tabela("Contatos")} c WHERE c."ProprietarioId" = @Proprietario
        """;

    public async Task<ContatoDto?> ObterAsync(string proprietario, Guid id, CancellationToken cancelamento)
    {
        var linha = await banco.Database.GetDbConnection().QuerySingleOrDefaultAsync<LinhaDeContato>(
            new CommandDefinition(Projetar + """ AND c."Id" = @Id""",
                new { Proprietario = proprietario, Id = id }, cancellationToken: cancelamento));
        return linha is null ? null : mapeador.Map<ContatoDto>(linha);
    }

    public async Task<PaginaDeContatos> ListarAsync(
        string proprietario, string? busca, int pagina, int tamanho, CancellationToken cancelamento)
    {
        var termo = busca?.Trim() ?? "";
        var telefone = TelefoneInternacional.ApenasDigitos(termo);
        var filtro = termo.Length == 0 ? "" : $"""
             AND ({Contem("NomeNormalizado", "Nome")} OR {Contem("Email", "Email")}
               OR (@BuscarTelefone AND {Contem("Telefone", "Telefone")}))
            """;
        var parametros = new
        {
            Proprietario = proprietario, Nome = termo.ToUpperInvariant(), Email = termo.ToLowerInvariant(),
            Telefone = telefone, BuscarTelefone = telefone.Length > 0 && !termo.Any(char.IsLetter),
            Tamanho = tamanho, Inicio = (pagina - 1) * tamanho
        };

        var conexao = banco.Database.GetDbConnection();
        var total = await conexao.ExecuteScalarAsync<int>(new CommandDefinition(
            $"""SELECT COUNT(*) FROM {banco.Tabela("Contatos")} c WHERE c."ProprietarioId" = @Proprietario""" + filtro,
            parametros, cancellationToken: cancelamento));
        var linhas = await conexao.QueryAsync<LinhaDeContato>(new CommandDefinition(
            Projetar + filtro + """ ORDER BY c."NomeNormalizado", c."Id" LIMIT @Tamanho OFFSET @Inicio""",
            parametros, cancellationToken: cancelamento));
        return new(mapeador.Map<List<ContatoDto>>(linhas), total, pagina, tamanho);
    }

    private string Contem(string coluna, string parametro) => banco is BancoPostgres
        ? $"""strpos(c."{coluna}", @{parametro}) > 0"""
        : $"""instr(c."{coluna}", @{parametro}) > 0""";
}

internal sealed class LinhaDeContato
{
    public string Id { get; init; } = "";
    public string Nome { get; init; } = "";
    public string Email { get; init; } = "";
    public string Telefone { get; init; } = "";
    public string PaisTelefone { get; init; } = "";
    public string? AvatarId { get; init; }
}

public sealed class MapeamentoDeContatos : Profile
{
    public MapeamentoDeContatos() => CreateMap<LinhaDeContato, ContatoDto>()
        .ConvertUsing(linha => new ContatoDto(Guid.Parse(linha.Id), linha.Nome, linha.Email,
            "+" + linha.Telefone, linha.PaisTelefone, linha.AvatarId == null ? null : Guid.Parse(linha.AvatarId)));
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Agenda.Api.Ajuda;

public sealed record FonteDeSuporte(string Id, string Titulo, string Secao, string Trecho)
{
    internal string Artigo => Id[..Id.LastIndexOf('-')];
}

public sealed partial class BaseDeSuporte
{
    private static readonly HashSet<string> PalavrasComuns =
        ["com", "como", "dos", "das", "por", "para", "que", "uma", "meu", "minha", "qual", "quando", "sem", "esta", "estou", "nao"];
    private readonly Entrada[] entradas;
    private readonly HashSet<string> vocabulario;

    public BaseDeSuporte()
    {
        var assembly = typeof(BaseDeSuporte).Assembly;
        entradas = assembly.GetManifestResourceNames()
            .Where(nome => nome.StartsWith("Suporte.", StringComparison.Ordinal) && nome.EndsWith(".md"))
            .Order(StringComparer.Ordinal)
            .SelectMany(nome =>
            {
                using var arquivo = new StreamReader(assembly.GetManifestResourceStream(nome)!);
                var partes = Regex.Split(arquivo.ReadToEnd(), @"(?m)^## ");
                var metadados = partes[0].Split('\n', StringSplitOptions.TrimEntries);
                var titulo = metadados[0].TrimStart('#', ' ');
                var codigos = Tokens(string.Join(' ', metadados.Skip(1))).Where(token => token.Contains('_')).ToHashSet();
                var aliases = Tokens(string.Join(' ', metadados.Where(linha => linha.StartsWith("Busca:"))
                    .Select(linha => linha[6..]))).ToHashSet();
                return partes.Skip(1).Select((parte, indice) =>
                {
                    var linhas = parte.Split('\n', 2, StringSplitOptions.TrimEntries);
                    var fonte = new FonteDeSuporte($"{nome[8..^3]}-{indice + 1}", titulo, linhas[0], linhas[1]);
                    return new Entrada(fonte, Tokens(titulo + " " + fonte.Secao).ToHashSet(),
                        Tokens(fonte.Trecho).ToHashSet(), codigos, aliases);
                });
            }).ToArray();
        vocabulario = entradas.SelectMany(entrada => entrada.Cabecalho.Concat(entrada.Aliases).Concat(entrada.Codigos)).ToHashSet();
        Fontes = entradas.Select(entrada => entrada.Fonte).ToArray();
    }

    public IReadOnlyList<FonteDeSuporte> Fontes { get; }

    public IReadOnlyList<FonteDeSuporte> Buscar(string pergunta) => Classificar(pergunta).Fontes;

    internal (IReadOnlyList<FonteDeSuporte> Fontes, bool CodigoExato) Classificar(string pergunta)
    {
        var tokens = Tokens(SemIdentificadores(pergunta)).Where(token => !PalavrasComuns.Contains(token)).Distinct().ToArray();
        var resultados = entradas.Select(entrada => new
            {
                entrada.Fonte,
                Codigo = tokens.Count(entrada.Codigos.Contains),
                Pontos = tokens.Sum(token => entrada.Cabecalho.Contains(token) ? 3 :
                    entrada.Aliases.Contains(token) ? 2 : entrada.Trecho.Contains(token) ? 1 : 0)
            }).ToArray();
        var codigoExato = resultados.Any(resultado => resultado.Codigo > 0);
        var fontes = resultados.Where(resultado => codigoExato ? resultado.Codigo > 0 : resultado.Pontos >= 3)
            .OrderByDescending(resultado => resultado.Codigo).ThenByDescending(resultado => resultado.Pontos)
            .Take(3).Select(resultado => resultado.Fonte).ToArray();
        return (fontes, codigoExato);
    }

    public string Contextualizar(string pergunta, IReadOnlyList<FonteDeSuporte> fontes)
    {
        var ids = fontes.Select(fonte => fonte.Id).ToHashSet();
        var termos = entradas.Where(entrada => ids.Contains(entrada.Fonte.Id))
            .SelectMany(entrada => entrada.Cabecalho.Concat(entrada.Trecho).Concat(entrada.Codigos).Concat(entrada.Aliases))
            .ToHashSet();
        return SelecionarTermos(pergunta, termos);
    }

    internal string ConsultaVetorial(string pergunta) => SelecionarTermos(pergunta, vocabulario);

    private static string SelecionarTermos(string pergunta, HashSet<string> termos) =>
        string.Join(' ', Tokens(SemIdentificadores(pergunta)).Where(token => termos.Contains(token) &&
            !PalavrasComuns.Contains(token)).Distinct().Take(20));

    private static string SemIdentificadores(string texto) => Identificadores().Replace(texto, " ");

    [GeneratedRegex(@"\S+@\S+|https?://\S+|\p{Nd}(?:[\s().+\-]*\p{Nd}){7,}|\b(?:bearer|api[_ -]?key|token|senha)\s*[:=]\s*\S+", RegexOptions.IgnoreCase)]
    private static partial Regex Identificadores();

    private static IEnumerable<string> Tokens(string texto)
    {
        var normalizado = string.Concat(texto.Normalize(NormalizationForm.FormD)
            .Where(letra => CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
        return Regex.Matches(normalizado, @"[a-z0-9_]{3,}").Select(termo => termo.Value);
    }

    private sealed record Entrada(FonteDeSuporte Fonte, HashSet<string> Cabecalho,
        HashSet<string> Trecho, HashSet<string> Codigos, HashSet<string> Aliases);
}

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Agenda.Api.Ajuda;

public sealed record FonteDeSuporte(string Id, string Titulo, string Secao, string Trecho);

public sealed class BaseDeSuporte
{
    private static readonly HashSet<string> PalavrasComuns =
        ["com", "como", "dos", "das", "por", "para", "que", "uma", "meu", "minha", "qual", "quando", "sem", "esta", "estou"];
    private readonly Entrada[] entradas;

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
                return partes.Skip(1).Select((parte, indice) =>
                {
                    var linhas = parte.Split('\n', 2, StringSplitOptions.TrimEntries);
                    var fonte = new FonteDeSuporte($"{nome[8..^3]}-{indice + 1}", titulo, linhas[0], linhas[1]);
                    return new Entrada(fonte, Tokens(titulo + " " + fonte.Secao).ToHashSet(),
                        Tokens(fonte.Trecho).ToHashSet(), codigos);
                });
            }).ToArray();
    }

    public IReadOnlyList<FonteDeSuporte> Buscar(string pergunta)
    {
        var tokens = Tokens(pergunta).Where(token => !PalavrasComuns.Contains(token)).Distinct().ToArray();
        return entradas.Select(entrada => new
            {
                entrada.Fonte,
                Pontos = tokens.Sum(token => entrada.Codigos.Contains(token) ? 20 :
                    entrada.Cabecalho.Contains(token) ? 3 : entrada.Trecho.Contains(token) ? 1 : 0)
            })
            .Where(resultado => resultado.Pontos >= 3)
            .OrderByDescending(resultado => resultado.Pontos)
            .Take(3)
            .Select(resultado => resultado.Fonte)
            .ToArray();
    }

    public string Contextualizar(string pergunta, IReadOnlyList<FonteDeSuporte> fontes)
    {
        var ids = fontes.Select(fonte => fonte.Id).ToHashSet();
        var termos = entradas.Where(entrada => ids.Contains(entrada.Fonte.Id))
            .SelectMany(entrada => entrada.Cabecalho.Concat(entrada.Trecho).Concat(entrada.Codigos))
            .ToHashSet();
        return string.Join(' ', Tokens(pergunta).Where(termos.Contains).Distinct());
    }

    private static IEnumerable<string> Tokens(string texto)
    {
        var normalizado = string.Concat(texto.Normalize(NormalizationForm.FormD)
            .Where(letra => CharUnicodeInfo.GetUnicodeCategory(letra) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
        return Regex.Matches(normalizado, @"[a-z0-9_]{3,}").Select(termo => termo.Value);
    }

    private sealed record Entrada(FonteDeSuporte Fonte, HashSet<string> Cabecalho,
        HashSet<string> Trecho, HashSet<string> Codigos);
}

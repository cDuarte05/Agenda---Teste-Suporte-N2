namespace Agenda.Api.Ajuda;

public sealed class RecuperadorDeSuporte(BaseDeSuporte baseDeSuporte, IndiceSemantico indice)
{
    public async Task<(IReadOnlyList<FonteDeSuporte> Fontes, string Modo)> Buscar(string pergunta,
        CancellationToken cancelamento)
    {
        var (lexical, codigoExato) = baseDeSuporte.Classificar(pergunta);
        if (codigoExato) return (lexical, "codigo");

        var semantico = await indice.Buscar(baseDeSuporte.ConsultaVetorial(pergunta), cancelamento);
        if (semantico.Count == 0) return (lexical, "textual");

        // Reciprocal Rank Fusion combina posições sem comparar escalas de pontuação distintas.
        var contagem = new Dictionary<string, int>();
        var fontes = Pontuar(lexical).Concat(Pontuar(semantico))
            .GroupBy(item => item.Fonte.Id)
            .Select(grupo => (Fonte: grupo.First().Fonte, Pontos: grupo.Sum(item => item.Pontos)))
            .OrderByDescending(item => item.Pontos)
            .Select(item => item.Fonte)
            .Where(fonte =>
            {
                var quantidade = contagem.GetValueOrDefault(fonte.Artigo);
                contagem[fonte.Artigo] = quantidade + 1;
                return quantidade < 2;
            })
            .Take(3)
            .ToArray();
        return (fontes, "hibrida");
    }

    private static IEnumerable<(FonteDeSuporte Fonte, double Pontos)> Pontuar(IReadOnlyList<FonteDeSuporte> fontes) =>
        fontes.Select((fonte, posicao) => (fonte, 1d / (61 + posicao)));
}

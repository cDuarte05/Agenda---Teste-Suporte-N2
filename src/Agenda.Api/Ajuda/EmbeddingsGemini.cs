using System.Net.Http.Json;
using System.Text.Json;

namespace Agenda.Api.Ajuda;

public interface IEmbeddingsDeSuporte
{
    bool Disponivel { get; }
    Task<float[][]?> Indexar(IReadOnlyList<FonteDeSuporte> fontes, CancellationToken cancelamento);
    Task<float[]?> Consultar(string termos, CancellationToken cancelamento);
}

public sealed class EmbeddingsGemini(IHttpClientFactory clientes, IConfiguration configuracao,
    ILogger<EmbeddingsGemini> logger) : IEmbeddingsDeSuporte
{
    public const string Modelo = "gemini-embedding-2";
    public const int Dimensoes = 384;
    private const string Raiz = "https://generativelanguage.googleapis.com/v1beta/models/";

    public bool Disponivel => !string.IsNullOrWhiteSpace(configuracao["GEMINI_API_KEY"]);

    public async Task<float[][]?> Indexar(IReadOnlyList<FonteDeSuporte> fontes, CancellationToken cancelamento)
    {
        var resposta = await Enviar<RespostaEmLote>("batchEmbedContents", new
        {
            requests = fontes.Select(fonte => Corpo($"title: {fonte.Titulo} · {fonte.Secao} | text: {fonte.Trecho}")).ToArray()
        }, cancelamento);
        return resposta?.Embeddings?.Select(embedding => embedding?.Values ?? []).ToArray();
    }

    public async Task<float[]?> Consultar(string termos, CancellationToken cancelamento) =>
        (await Enviar<RespostaConsulta>("embedContent", Corpo($"task: search result | query: {termos}"),
            cancelamento))?.Embedding?.Values;

    private static object Corpo(string texto) => new
    {
        model = "models/" + Modelo,
        content = new { parts = new[] { new { text = texto } } },
        outputDimensionality = Dimensoes
    };

    private async Task<T?> Enviar<T>(string operacao, object corpo, CancellationToken cancelamento) where T : class
    {
        var chave = configuracao["GEMINI_API_KEY"];
        if (string.IsNullOrWhiteSpace(chave)) return null;
        using var cliente = clientes.CreateClient("Gemini");
        using var pedido = new HttpRequestMessage(HttpMethod.Post, Raiz + Modelo + ":" + operacao);
        pedido.Headers.Add("x-goog-api-key", chave);
        pedido.Content = JsonContent.Create(corpo);
        try
        {
            using var resposta = await cliente.SendAsync(pedido, cancelamento);
            if (resposta.IsSuccessStatusCode)
                return await resposta.Content.ReadFromJsonAsync<T>(cancellationToken: cancelamento);
            logger.LogWarning("Embeddings Gemini indisponíveis, operação {Operacao}, HTTP {Status}",
                operacao, (int)resposta.StatusCode);
        }
        catch (Exception falha) when (falha is HttpRequestException or JsonException or NotSupportedException ||
            falha is OperationCanceledException && !cancelamento.IsCancellationRequested)
        {
            logger.LogWarning("Falha em embeddings Gemini, operação {Operacao}, tipo {Tipo}",
                operacao, falha.GetType().Name);
        }

        return null;
    }

    private sealed record Vetor(float[]? Values);
    private sealed record RespostaEmLote(Vetor?[]? Embeddings);
    private sealed record RespostaConsulta(Vetor? Embedding);
}

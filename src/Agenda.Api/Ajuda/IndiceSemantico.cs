using System.Security.Cryptography;
using System.Text.Json;

namespace Agenda.Api.Ajuda;

public sealed class IndiceSemantico(BaseDeSuporte baseDeSuporte, IEmbeddingsDeSuporte provedor,
    IConfiguration configuracao, TimeProvider relogio, ILogger<IndiceSemantico> logger)
{
    private readonly SemaphoreSlim montagem = new(1);
    private volatile float[][]? vetores;
    private DateTimeOffset tentarApos;

    public async Task<IReadOnlyList<FonteDeSuporte>> Buscar(string termos, CancellationToken cancelamento)
    {
        if (!provedor.Disponivel || string.IsNullOrWhiteSpace(termos)) return [];
        var indice = vetores ?? await Carregar(cancelamento);
        if (indice is null) return [];
        var consulta = await provedor.Consultar(termos, cancelamento);
        if (!VetorValido(consulta)) return [];

        return indice.Select((vetor, i) => (Fonte: baseDeSuporte.Fontes[i], Relevancia: Cosseno(consulta!, vetor)))
            .Where(item => item.Relevancia >= 0.55)
            .OrderByDescending(item => item.Relevancia)
            .Take(6).Select(item => item.Fonte).ToArray();
    }

    private async Task<float[][]?> Carregar(CancellationToken cancelamento)
    {
        if (!await montagem.WaitAsync(0, cancelamento)) return null;
        try
        {
            if (vetores is not null || relogio.GetUtcNow() < tentarApos) return vetores;
            var caminho = CaminhoDoIndice();
            var candidatos = caminho is null ? null : await Ler(caminho, cancelamento);
            if (!IndiceValido(candidatos))
            {
                candidatos = await provedor.Indexar(baseDeSuporte.Fontes, cancelamento);
                if (!IndiceValido(candidatos))
                {
                    tentarApos = relogio.GetUtcNow().AddMinutes(1);
                    return null;
                }
                if (caminho is not null) await Gravar(caminho, candidatos!, cancelamento);
            }
            vetores = candidatos;
            return vetores;
        }
        finally
        {
            montagem.Release();
        }
    }

    private string? CaminhoDoIndice()
    {
        if (configuracao["RAG_DIRETORIO_INDICE"] is not { Length: > 0 } diretorio) return null;
        var revisao = JsonSerializer.SerializeToUtf8Bytes(new
        {
            Formato = 1, EmbeddingsGemini.Modelo, EmbeddingsGemini.Dimensoes, baseDeSuporte.Fontes
        });
        return Path.Combine(diretorio, $"suporte-{Convert.ToHexString(SHA256.HashData(revisao))}.json");
    }

    private async Task<float[][]?> Ler(string caminho, CancellationToken cancelamento)
    {
        try
        {
            var arquivo = new FileInfo(caminho);
            if (!arquivo.Exists || arquivo.Length > 2_000_000) return null;
            await using var fluxo = arquivo.OpenRead();
            return await JsonSerializer.DeserializeAsync<float[][]>(fluxo, cancellationToken: cancelamento);
        }
        catch (Exception falha) when (falha is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning("Índice RAG local ilegível, tipo {Tipo}", falha.GetType().Name);
            return null;
        }
    }

    private async Task Gravar(string caminho, float[][] indice, CancellationToken cancelamento)
    {
        var temporario = caminho + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(caminho) ?? ".");
            await File.WriteAllBytesAsync(temporario, JsonSerializer.SerializeToUtf8Bytes(indice), cancelamento);
            File.Move(temporario, caminho, overwrite: true);
        }
        catch (Exception falha) when (falha is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("Não foi possível persistir o índice RAG, tipo {Tipo}", falha.GetType().Name);
        }
        finally
        {
            try { File.Delete(temporario); }
            catch (Exception falha) when (falha is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Falha ao limpar o arquivo temporário do índice RAG, tipo {Tipo}", falha.GetType().Name);
            }
        }
    }

    private bool IndiceValido(float[][]? indice) =>
        indice?.Length == baseDeSuporte.Fontes.Count && indice.All(VetorValido);

    private static bool VetorValido(float[]? vetor) =>
        vetor?.Length == EmbeddingsGemini.Dimensoes && vetor.All(float.IsFinite) && vetor.Any(valor => valor != 0);

    private static double Cosseno(float[] a, float[] b)
    {
        double ab = 0, aa = 0, bb = 0;
        for (var i = 0; i < a.Length; i++)
        {
            ab += (double)a[i] * b[i];
            aa += (double)a[i] * a[i];
            bb += (double)b[i] * b[i];
        }
        return ab / Math.Sqrt(aa * bb);
    }
}

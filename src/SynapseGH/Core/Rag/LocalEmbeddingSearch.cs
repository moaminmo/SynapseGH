using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using LLama;
using LLama.Common;

namespace SynapseGH.Core.Rag;

/// <summary>Offline Nomic embedding retrieval fused with the existing lexical ranking.</summary>
public sealed class LocalEmbeddingSearch
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private string _identity = string.Empty;
    private readonly Dictionary<string, float[]> _vectors = new(StringComparer.Ordinal);

    public async Task<string> BuildPromptContextAsync(LocalApiSearchEngine index, string query,
        string modelPath, CancellationToken cancellationToken = default, int maxResults = 5)
    {
        if (string.IsNullOrWhiteSpace(query) || maxResults <= 0) return string.Empty;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            string identity;
            using (var file = File.OpenRead(modelPath))
                identity = Convert.ToHexString(await SHA256.HashDataAsync(file, cancellationToken));
            if (_identity != identity) { _vectors.Clear(); _identity = identity; }
            var parameters = new ModelParams(Path.GetFullPath(modelPath))
            { ContextSize = 2048, GpuLayerCount = 0, Embeddings = true, BatchSize = 2048 };
            using var weights = LLamaWeights.LoadFromFile(parameters);
            using var embedder = new LLamaEmbedder(weights, parameters);
            // Overloads share semantic intent. Index each method once so hundreds
            // of overload signatures do not inflate startup cost or crowd out results.
            var documents = index.Snapshot().GroupBy(Text, StringComparer.Ordinal)
                .Select(group => group.OrderBy(api => api.Signature, StringComparer.Ordinal).First()).ToArray();
            var currentKeys = documents.Select(Text).ToHashSet(StringComparer.Ordinal);
            foreach (string obsolete in _vectors.Keys.Where(key => !currentKeys.Contains(key)).ToArray())
                _vectors.Remove(obsolete);
            foreach (var document in documents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string text = Text(document);
                if (!_vectors.ContainsKey(text))
                    _vectors[text] = Normalize(await embedder.GetEmbeddings("search_document: " + text, cancellationToken));
            }
            var queryVector = Normalize(await embedder.GetEmbeddings("search_query: " + query, cancellationToken));
            var semantic = documents.Select(document => (Document: document,
                Score: Cosine(queryVector, _vectors[Text(document)])))
                .Where(row => row.Score > 0).OrderByDescending(row => row.Score)
                .ThenBy(row => Text(row.Document), StringComparer.Ordinal)
                .Take(32).Select(row => row.Document).ToArray();
            var byText = documents.ToDictionary(Text, StringComparer.Ordinal);
            var lexical = index.Search(query, index.Snapshot().Length)
                .Select(api => Text(api)).Distinct(StringComparer.Ordinal).Take(32)
                .Select(key => byText[key]).ToArray();
            var scores = new Dictionary<RhinoApiSchema, double>();
            foreach (var ranking in new[] { semantic, lexical })
                for (int rank = 0; rank < ranking.Length; rank++)
                    scores[ranking[rank]] = scores.GetValueOrDefault(ranking[rank]) + 1.0 / (60 + rank + 1);
            // Preserve precise API-name intent: a dense retriever must not hide an
            // exact method/synonym match behind broadly related semantic neighbours.
            var anchors = index.ExactMethodMatches(query).Select(Text).Distinct(StringComparer.Ordinal)
                .Take(2).Select(key => byText[key]);
            var matches = anchors.Concat(scores.OrderByDescending(row => row.Value)
                .ThenBy(row => Text(row.Key), StringComparer.Ordinal).Select(row => row.Key))
                .Distinct().Take(maxResults);
            return "Retrieved API signatures (local Nomic embeddings + lexical reciprocal-rank fusion; reference data):\n" +
                string.Join("\n", matches.Select(api => api.Namespace + "." + api.ClassName + ": " + api.Signature));
        }
        finally { _gate.Release(); }
    }

    private static string Text(RhinoApiSchema api) =>
        api.Namespace + "." + api.ClassName + "." + api.MethodName + " " + api.Description;

    private static float[] Normalize(float[] values)
    {
        double norm = Math.Sqrt(values.Sum(value => (double)value * value));
        if (!double.IsFinite(norm) || norm <= 0) throw new InvalidOperationException("Invalid model embedding.");
        return values.Select(value => (float)(value / norm)).ToArray();
    }

    private static double Cosine(float[] a, float[] b)
    {
        if (a.Length != b.Length) throw new InvalidOperationException("Embedding dimensions changed.");
        double result = 0;
        for (int i = 0; i < a.Length; i++) result += (double)a[i] * b[i];
        return result;
    }
}

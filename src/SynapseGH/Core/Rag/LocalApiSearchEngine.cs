using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SynapseGH.Core.Rag
{
    /// <summary>
    /// Represents an indexed RhinoCommon API method schema for local semantic search retrieval.
    /// </summary>
    public sealed class RhinoApiSchema
    {
        public string Namespace { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string MethodName { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string[] Keywords { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// Specialized domain-specific search engine combining synonym mapping, token overlaps, 
    /// and weighted text scoring for precise CAD API retrieval.
    /// </summary>
    public sealed class LocalApiSearchEngine
    {
        private readonly List<RhinoApiSchema> _apiIndex = new();
        public RhinoApiSchema[] Snapshot() => _apiIndex.ToArray();

        public IEnumerable<RhinoApiSchema> ExactMethodMatches(string query)
        {
            var names = new HashSet<string>(Tokenize(query), StringComparer.OrdinalIgnoreCase);
            foreach (string token in names.ToArray())
                if (SynonymMap.TryGetValue(token, out var synonyms)) names.UnionWith(synonyms);
            return Search(query, _apiIndex.Count).Where(api => names.Contains(api.MethodName) ||
                (api.MethodName.StartsWith("Create", StringComparison.Ordinal) && names.Contains(api.MethodName[6..])));
        }

        // High-performance static dictionary mapping abstract CAD/architectural design terms to native RhinoCommon API methods
        private static readonly Dictionary<string, string[]> SynonymMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "cut", new[] { "Split", "Trim", "BooleanDifference", "Intersection" } },
            { "slice", new[] { "Split", "Section", "Contour" } },
            { "combine", new[] { "Join", "Union", "BooleanUnion" } },
            { "meld", new[] { "Join", "Union" } },
            { "subtract", new[] { "Difference", "BooleanDifference" } },
            { "hollow", new[] { "Shell", "Offset" } },
            { "round", new[] { "Fillet", "Chamfer" } },
            { "smooth", new[] { "Rebuild", "Smooth", "Fair" } },
            { "skin", new[] { "Loft", "RuledSurface" } },
            { "cap", new[] { "CapPlanarHoles" } },
            { "extrude", new[] { "Extrude", "Sweep" } }
        };

        /// <summary>
        /// Registers a new API schema metadata into the local search index database.
        /// </summary>
        public void RegisterApi(RhinoApiSchema schema)
        {
            if (schema == null) throw new ArgumentNullException(nameof(schema));
            _apiIndex.Add(schema);
        }

        /// <summary>
        /// Performs a high-performance weighted keyword search over the registered RhinoCommon index.
        /// </summary>
        /// <param name="query">The user's natural language instruction or query phrase.</param>
        /// <param name="maxResults">The maximum number of matched API references to retrieve.</param>
        /// <returns>A ranked list of the most structurally and semantically relevant API methods.</returns>
        public IEnumerable<RhinoApiSchema> Search(string query, int maxResults = 5)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return Enumerable.Empty<RhinoApiSchema>();
            }

            // Standardize query text
            var normalizedQuery = query.ToLowerInvariant();
            var queryTokens = Tokenize(normalizedQuery);

            // Expand query with domain-specific CAD synonyms to bridge semantic gaps
            var expandedTokens = new HashSet<string>(queryTokens, StringComparer.OrdinalIgnoreCase);
            foreach (var token in queryTokens)
            {
                if (SynonymMap.TryGetValue(token, out var synonyms))
                {
                    foreach (var synonym in synonyms)
                    {
                        expandedTokens.Add(synonym);
                    }
                }
            }

            var scoredResults = new List<(RhinoApiSchema Schema, double Score)>();

            foreach (var schema in _apiIndex)
            {
                double score = 0.0;

                // 1. Direct Class and Method Name exact matching (Highest weight)
                foreach (var token in expandedTokens)
                {
                    if (schema.MethodName.Equals(token, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 15.0;
                    }
                    if (schema.ClassName.Equals(token, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 10.0;
                    }
                    
                    // Partial matching inside class or method name (e.g. "split" matching "SplitPoint")
                    if (schema.MethodName.Contains(token, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 5.0;
                    }
                }

                // 2. Keyword overlap scoring
                foreach (var keyword in schema.Keywords)
                {
                    if (expandedTokens.Contains(keyword))
                    {
                        score += 3.0;
                    }
                }

                // 3. Contextual Description scoring (Lowest weight, used for tiebreaking)
                var descriptionWords = Tokenize(schema.Description.ToLowerInvariant());
                int matchCount = descriptionWords.Intersect(expandedTokens, StringComparer.OrdinalIgnoreCase).Count();
                score += matchCount * 1.5;

                if (score > 0)
                {
                    scoredResults.Add((schema, score));
                }
            }

            // Return sorted results by ranking score descending
            return scoredResults
                .OrderByDescending(r => r.Score)
                .Take(maxResults)
                .Select(r => r.Schema);
        }

        public string BuildPromptContext(string query, int maxResults = 5)
        {
            var matches = Search(query, maxResults).ToArray();
            return matches.Length == 0 ? string.Empty :
                "Retrieved API signatures from the local index (reference data):\n" +
                string.Join("\n", matches.Select(api => api.Namespace + "." + api.ClassName + ": " + api.Signature));
        }

        public void RegisterPublicMethods(Type type)
        {
            foreach (var method in type.GetMethods(System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName)
                .OrderBy(m => m.ToString(), StringComparer.Ordinal))
            {
                RegisterApi(new RhinoApiSchema { Namespace = type.Namespace ?? "", ClassName = type.Name,
                    MethodName = method.Name, Signature = method.ToString() ?? method.Name });
            }
        }

        /// <summary>
        /// Helper utility to tokenize string inputs by removing punctuation and extracting individual words.
        /// </summary>
        private static string[] Tokenize(string text)
        {
            return Regex.Split(text, @"[^a-zA-Z0-9]")
                .Where(s => !string.IsNullOrWhiteSpace(s) && s.Length > 2)
                .ToArray();
        }
    }
}

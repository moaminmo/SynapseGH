# Offline semantic API retrieval

The Grasshopper component now has an optional **Embedding Model (EM)** input, appended after the existing inputs. Supply a local Nomic Embed Text v1.5 GGUF; leave blank for lexical-only retrieval. The implementation uses actual CPU embeddings with `search_document:` / `search_query:` prefixes, normalized cosine similarity and reciprocal-rank fusion (k=60) with lexical results. No external API receives the prompt or API index.

Index vectors are cached per component and exact model SHA-256, obsolete entries are removed, and cancelled work is not published. Model weights are scoped to retrieval and released before generation. First-use indexing runs in the component's background task and can be slower than subsequent queries. Invalid model files fail visibly rather than silently pretending semantic retrieval succeeded.

```powershell
dotnet run --project integration/EmbeddingSmoke -c Release -- 'C:/models/nomic-embed-text-v1.5.Q4_K_M.gguf'
# Optional extra check against the actual installed SDK method corpus:
dotnet run --project integration/EmbeddingSmoke -c Release -- 'C:/models/nomic-embed-text-v1.5.Q4_K_M.gguf' 'C:/Program Files/Rhino 8/System/RhinoCommon.dll'
```

Local evaluation on 2026-09-19: the eight-case synthetic paraphrase fixture obtained recall@3 **2/8 lexical**, **8/8 hybrid**. The model is the official [Nomic GGUF](https://huggingface.co/nomic-ai/nomic-embed-text-v1.5-GGUF), revision `0188c9b`, Q4_K_M, SHA-256 `d4e388894e09cf3816e8b0896d81d265b55e7a9fff9ab03fe8bf4ef5e11295ac`. Its separately distributed weights use Apache-2.0 and are not included in this repository.

This small deterministic fixture checks the implementation, not general semantic superiority, multilingual performance or generated-code correctness. Nomic v1.5 is an English embedding model. Reflection-only signatures contain less semantic context than authored descriptions. No ANN index or reranker is claimed; exhaustive vector scoring is appropriate for this bounded API corpus. Compare held-out real tasks before making broader quality claims.

Overloads share one semantic index entry per namespace/class/method/description. Retrieval shows a deterministic representative signature; inspect the SDK for other overloads. Rank fusion follows [Cormack et al. (2009)](https://cormack.uwaterloo.ca/cormacksigir09-rrf.pdf).

Exact API-name matches (including registered synonyms with an optional Create prefix) reserve up to two results before rank fusion. An installed-SDK regression exposed loss of an exact BooleanDifference intent under unguarded fusion; this rule preserves precise API requests. It is an explicit retrieval policy, not a guarantee for arbitrary natural-language prompts.

The optional SDK check also passed against 598 real installed Rhino 8 signatures (Curve/Brep/Mesh), retrieving CreateBooleanDifference for the subtraction request. This is a corpus-integration regression, not 598 independently evaluated user queries.

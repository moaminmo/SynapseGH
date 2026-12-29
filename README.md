# SynapseGH

Grasshopper plugin for generating Rhino Python scripts with a locally supplied GGUF model. It combines selected-canvas context with API signatures reflected from the loaded RhinoCommon assembly, returning code in review mode by default with an opt-in execution toggle.

![Local Nomic embedding retrieval vs lexical search](publication/evidence.png)

On the [eight-paraphrase test corpus](publication/README.md), optional local Nomic embeddings with reciprocal-rank fusion place the target API in the top three for 8/8 queries compared to 2/8 for lexical search alone. Exact method intent is preserved during rank fusion.

## How it works

- **API indexing (`src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs`):** Reflects public methods on `Curve`, `Brep`, `Mesh`, and `Surface` from RhinoCommon. Supports weighted keyword/synonym search, or hybrid search fused with cosine-ranked local Nomic Embed Text v1.5 GGUF embeddings when connected to the **Embedding Model (EM)** input.
- **Inference lifecycle (`src/SynapseGH/Core/Llm/LocalLlmController.cs`):** Runs CPU inference on a background thread under a shared semaphore, reloading when the model path changes and dispatching completion back to the Rhino UI thread.
- **Execution (`src/SynapseGH/Core/Agent/LocalPythonExecutor.cs`):** Defaults to review mode. When execution is explicitly enabled, runs Python through RhinoCode with explicit language initialization and reports runtime exceptions.

```mermaid
flowchart LR
    A["Prompt + canvas selection"] --> B["Local SDK hybrid retrieval"]
    B --> C["GGUF generation on CPU"]
    C --> D["Review / opt-in execution"]
```

## Build and test

Requires .NET 8 and Rhino with `Rhino.Runtime.Code.dll` (model weights are not included):

```sh
dotnet build src/SynapseGH/SynapseGH.csproj -c Release
dotnet run --project tests/CoreChecks.csproj -c Release
```

To copy the built assembly into Grasshopper's plugin directory, pass `-p:DeployToGrasshopper=true` and restart Rhino.

## Verification

| Area | Source | Checks |
|---|---|---|
| Lexical API retrieval & prompt context | [`LocalApiSearchEngine.cs`](src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs) | [`tests/Program.cs`](tests/Program.cs) |
| Model lifecycle & RhinoCode execution | [`LocalLlmController.cs`](src/SynapseGH/Core/Llm/LocalLlmController.cs), [`LocalPythonExecutor.cs`](src/SynapseGH/Core/Agent/LocalPythonExecutor.cs) | [integration/](integration/README.md), [VALIDATION.md](VALIDATION.md) |
| Optional embedding retrieval | [integration/EmbeddingSmoke/](integration/EmbeddingSmoke/README.md) | 8-paraphrase fixture |

See [CLAIMS.md](CLAIMS.md), [VALIDATION.md](VALIDATION.md), and [CHANGELOG.md](CHANGELOG.md) for details.

## Limitations

- CPU inference backend only.
- Reflected signatures are .NET declarations, not Python usage examples.
- The 8-paraphrase fixture checks rank fusion behavior, not general model quality.
- Opt-in script execution runs with Rhino's process permissions (no sandbox or rollback), and cancellation cannot preempt a running native script.

## License

MIT License. See [LICENSE](LICENSE).

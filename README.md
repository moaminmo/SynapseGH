# SynapseGH
<!-- publication-example -->

![Local models. Traceable API retrieval.](publication/evidence.png)

The real local embedding fixture retrieves the target API among the top three results for all eight paraphrases; lexical search finds two. This is a small, published test corpus, not a general model-quality claim. Exact API intent is preserved during rank fusion.

[Run this example](publication/README.md) · [Release scope](SOURCE-RELEASE.md) · [Introduction draft](publication/linkedin.md)

## Implemented workflow

- Local GGUF code drafting with review mode as the default.
- SDK signatures combined with optional local Nomic embeddings and rank fusion.
- RhinoCode execution with explicit language initialization and runtime-error reporting.

<!-- /publication-example -->

[Source release and practical use](SOURCE-RELEASE.md) · [Report a reproducible issue](CONTRIBUTING.md)


**Research software · MIT · Source and validation available**

Generate Rhino Python with a locally supplied GGUF model. The component combines selected-canvas context with API signatures retrieved from the loaded RhinoCommon assembly, then returns code for review or an explicitly enabled execution loop.

[Quick start](#build-and-test) · [Implementation evidence](CLAIMS.md) · [Validation](VALIDATION.md) · [Contributing](CONTRIBUTING.md)

## How it works

Public methods of Curve, Brep, Mesh and Surface are indexed through reflection. Weighted keyword and synonym matching retrieves signatures that are inserted into the generation prompt. Model loading and inference share a semaphore. Changing the model path reloads the model. Generation runs in the background; completion and script invocation are dispatched to the Rhino UI thread.

```mermaid
flowchart LR
    A["Prompt + canvas selection"]
    B["Local SDK hybrid retrieval"]
    C["GGUF generation on CPU"]
    D["Review / opt-in execution"]
    A --> B --> C --> D
```

## Optional semantic retrieval

Connect a local Nomic Embed Text v1.5 GGUF to **Embedding Model (EM)** for cosine-ranked embeddings fused with lexical results. Blank retains lexical retrieval. [Reproduction and measured scope](integration/EmbeddingSmoke/README.md).

## Build and test

Install .NET 8 and Rhino with `Rhino.Runtime.Code.dll` available.

```sh
dotnet build src/SynapseGH/SynapseGH.csproj -c Release
dotnet run --project tests/CoreChecks.csproj -c Release
```

The build does not install the plugin automatically. For deliberate local deployment, use `-p:DeployToGrasshopper=true`; restart Rhino to load updated assemblies. Model weights are not included and have their own license terms.

## Implementation and evidence

| Capability | Implementation | Verification |
|---|---|---|
| Lexical API search | [Code](src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs) | [Evidence](tests/Program.cs): Synonym ranking, empty query and result limit |
| Real signatures in prompt context | [Code](src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs) | [Evidence](tests/Program.cs): Reflection indexing and retrieved prompt content |
| Model and component lifecycle | [Code](src/SynapseGH/Core/Llm/LocalLlmController.cs) | [Evidence](VALIDATION.md): Real GGUF and Rhino execution passed; see [integration checks](integration/README.md) |
| Review and execution loop | [Code](src/SynapseGH/Core/Agent/LocalPythonExecutor.cs) | [Evidence](VALIDATION.md): Review by default; arithmetic, sphere volume and runtime-error checks passed |

**Local validation:** 6 headless checks. Tests were run on Windows x64; this is a local result, not a remote CI badge. See [VALIDATION.md](VALIDATION.md) for commands and untested integration boundaries.

## Scope and assumptions

CPU backend only in this distribution. Retrieval supports lexical search or optional local Nomic embeddings with reciprocal-rank fusion. The [embedding evaluation](integration/EmbeddingSmoke/README.md) covers eight paraphrases; broad model quality has not been established. Reflected signatures are .NET references, not guaranteed Python examples. A bounded real GGUF → Python → RhinoCode fixture passed; see [integration evidence](integration/README.md). Optional execution has the Rhino process permissions and no sandbox or rollback; cancellation cannot preempt a running native script. Success records completion without an exception and does not prove geometric correctness. Model files have their own licenses.

## Method references

[Rhino asynchronous scripting](https://developer.rhino3d.com/guides/scripting/advanced-async/)

References identify underlying methods and platforms. They do not establish novelty or comparative superiority of this implementation.

## Development

Changes and validation are recorded in [CHANGELOG.md](CHANGELOG.md) and [CLAIMS.md](CLAIMS.md). Issues are most useful with a minimal input, expected output, actual output and environment versions. See [CONTRIBUTING.md](CONTRIBUTING.md).

Copyright Mohammad Amin Moradi. Distributed under the [MIT License](LICENSE).


## Current source release

[Current release checks](RELEASE_CHECK.md) - locally checked 22 September 2026; research source distribution.

# Implementation evidence

Reviewed 2026-09-16. A passing build is distinguished from executed numerical tests and interactive host validation.

| Capability | Implementation | Verification |
|---|---|---|
| Lexical API search | [Code](src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs) | [Evidence](tests/Program.cs): Synonym ranking, empty query and result limit |
| Real signatures in prompt context | [Code](src/SynapseGH/Core/Rag/LocalApiSearchEngine.cs) | [Evidence](tests/Program.cs): Reflection indexing and retrieved prompt content |
| Model and component lifecycle | [Code](src/SynapseGH/Core/Llm/LocalLlmController.cs) | [Evidence](VALIDATION.md): Real GGUF and Rhino execution passed; see [integration checks](integration/README.md) |
| Review and execution loop | [Code](src/SynapseGH/Core/Agent/LocalPythonExecutor.cs) | [Evidence](VALIDATION.md): Review by default; arithmetic, sphere volume and runtime-error checks passed |

## Second-review corrections

SDK reflection index connected to prompts; model-path reload; CPU-only input contract; cancellation on removal; UI-thread completion; deferred disposal; pre-execution cancellation check.

## Explicit boundaries

CPU backend only in this distribution. Retrieval supports lexical search or optional local Nomic embeddings with reciprocal-rank fusion. The [embedding evaluation](integration/EmbeddingSmoke/README.md) covers eight paraphrases; broad model quality has not been established. Reflected signatures are .NET references, not guaranteed Python examples. A bounded real GGUF → Python → RhinoCode fixture passed; see [integration evidence](integration/README.md). Optional execution has the Rhino process permissions and no sandbox or rollback; cancellation cannot preempt a running native script. Success records completion without an exception and does not prove geometric correctness. Model files have their own licenses.

## Evidence scope

6 headless checks. These checks cover the stated fixtures; they are not a proof of correctness on all inputs. No universal performance, state-of-the-art, production-readiness or scientific novelty claim is made. The repository includes CI configuration; remote CI execution has not been asserted.

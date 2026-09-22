# Validation

## Host update — 2026-09-19

Fixed direct RhinoCode Python language initialization. Real GGUF generation, arithmetic, analytical sphere volume and runtime-error reporting passed. [Environment, commands and boundaries](integration/README.md).

## Current review — 2026-09-16

**Executed suite:** 6 headless checks.

Reproduce with the build and test commands in [README.md](README.md). The local environment used Windows x64, CPython 3.14, Rust 1.96 and the installed .NET / native SDKs. Exact dependencies are recorded in package manifests and lockfiles. Native Python extensions were rebuilt in release mode before testing.

SDK reflection index connected to prompts; model-path reload; CPU-only input contract; cancellation on removal; UI-thread completion; deferred disposal; pre-execution cancellation check.

See [CLAIMS.md](CLAIMS.md) for direct implementation-to-test links.

## Remaining validation boundaries

CPU backend only in this distribution. Retrieval supports lexical search or optional local Nomic embeddings with reciprocal-rank fusion. The [embedding evaluation](integration/EmbeddingSmoke/README.md) covers eight paraphrases; broad model quality has not been established. Reflected signatures are .NET references, not guaranteed Python examples. A bounded real GGUF → Python → RhinoCode fixture passed; see [integration evidence](integration/README.md). Optional execution has the Rhino process permissions and no sandbox or rollback; cancellation cannot preempt a running native script. Success records completion without an exception and does not prove geometric correctness. Model files have their own licenses.

The linked production model controller and executor were exercised in Rhino; the full Grasshopper UI lifecycle remains outside this fixture. Record host version, input model, expected geometry, observed output and logs when performing integration tests. Report benchmark inputs, hardware, release profile, repetitions and raw measurements before making comparative performance claims.

<details>
<summary>First-review historical record (superseded where the current review differs)</summary>

# Validation record

Date: 2026-09-16. Local platform: Windows x64, CPython 3.14.2, Rust/Cargo 1.96.0, .NET SDK 10.0.300. Native C++: MSVC 19.51. The .NET core-check projects target .NET 8.

## Observed results

Plugin build passed with zero warnings. Three headless keyword search checks passed. No GGUF model was loaded and no generated code was executed during this audit.

Automated test/check count: **3**. These are small regression suites, not complete correctness evidence. Build success and host runtime validation are separate. CI definitions are supplied; GitHub-hosted runs have not yet occurred.

## Corrections in this revision

- Made build-time installation opt-in and pinned Rhino SDK references.
- Removed unused ONNX/Newtonsoft direct dependencies; treated RhinoCode and its private dependencies as host-resolved.
- Serialized model inference against reload/disposal, removed newline stop token and added trigger edge detection.
- Moved script invocation to the host UI thread and made code review the default mode.
- Added MIT license as requested.

## Remaining release gates

- Test an explicitly licensed model, repeated prompts, model-path changes, removal during inference and host shutdown.
- Validate RhinoCode runtime-error reporting: a successful invocation is not a compiler or geometry proof.
- Execution has no sandbox, rollback or hard timeout; correction attempts can repeat side effects.
- The CPU backend does not establish GPU compatibility; retrieval helpers are not an evaluated RAG pipeline.

## Reproduce

Run the commands in README.md from a fresh checkout. Record dependency lockfiles, operating system, host version and full test output. For benchmarks also report CPU, release profile, input generator, repetitions and raw timings. No general performance, novelty, manufacturability or security guarantee follows from the present tests.

Status: suitable for transparent source review as a research prototype. A stable production release is not certified by this record.


</details>

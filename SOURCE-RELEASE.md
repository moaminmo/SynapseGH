# Source release review — 19 September 2026

## Intended use

**Local code drafting with Rhino API retrieval.** This is a source distribution for reproducible research and supervised evaluation. A public source release does not certify a machine, material, building or autonomous workflow.

| Contract | Current implementation |
|---|---|
| Input | A separately licensed local GGUF model, prompt and installed Rhino SDK |
| Output | Draft Python, retrieved signatures and optional execution logs |
| Executed local checks | 6 headless checks and plugin build |
| Implementation | [Source](src/SynapseGH/Core) |
| Reproducible evidence | [Tests](tests/Program.cs) |

## Workshop or laboratory workflow

Begin in review mode, verify retrieved APIs, inspect generated code, and execute only on a disposable model after reviewing its effects. Record model hash and inference settings.

Record the input checksum, source revision, dependency versions, host version, units, tolerances, settings and output checksum for every evaluated specimen. The example fixtures establish specific behaviours; representative project data must be evaluated separately.

## Acceptance still required

A bounded real GGUF/RhinoCode fixture passed, including analytical geometry and runtime-error reporting; see [integration evidence](integration/README.md). Broader model quality and component lifecycle are not established. Optional execution has full host permissions.

No comparison in this review establishes universal optimality or state-of-the-art superiority. Algorithm choice is justified by the task and tested numerical behaviour. Independent benchmarks should compare the same inputs, correctness criteria and hardware, retaining raw timings and failure cases.

## Publication package

- README, license, source, build metadata and regression tests are included.
- Publish each project as a separate repository, preserving third-party attribution.
- Build from the documented dependencies; proprietary SDKs and compiled outputs are excluded from the source archive.
- Run the provided CI on the actual repository before tagging a release. Local results are not GitHub-hosted CI results.
- Cite the exact version or commit used; no DOI, paper acceptance or external certification is asserted.

## Retained publication evidence

The [executed example](publication/README.md) includes raw results, a reproducible figure, source links and a SHA-256 manifest. The [introduction draft](publication/linkedin.md) describes this evidence within its tested scope.

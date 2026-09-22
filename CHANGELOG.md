# Changelog

## 2026-09-19 — numerical and retrieval follow-up

Added optional local Nomic embedding retrieval with reciprocal-rank fusion and an appended Embedding Model input. Model-hash-bound embedding cache, cancellation and real-model retrieval evaluation are included. Corrected the Success tooltip to describe execution rather than geometric verification.


## 2026-09-19

Fixed direct RhinoCode Python language initialization. Real GGUF generation, arithmetic, analytical sphere volume and runtime-error reporting passed. See [reproduction instructions](integration/README.md).


## Unreleased — source release review, 2026-09-18

Re-ran the available automated checks and reviewed implementation boundaries.

Added a practical source-release guide, reproducible issue form and citation metadata; refreshed README navigation and evidence. See [SOURCE-RELEASE.md](SOURCE-RELEASE.md) for remaining acceptance gates.

## Unreleased — second review, 2026-09-16

SDK reflection index connected to prompts; model-path reload; CPU-only input contract; cancellation on removal; UI-thread completion; deferred disposal; pre-execution cancellation check.

Added an illustrated README and a capability-to-evidence matrix.

## Unreleased — 2026-09-16

- Made build-time installation opt-in and pinned Rhino SDK references.
- Removed unused ONNX/Newtonsoft direct dependencies; treated RhinoCode and its private dependencies as host-resolved.
- Serialized model inference against reload/disposal, removed newline stop token and added trigger edge detection.
- Moved script invocation to the host UI thread and made code review the default mode.
- Added MIT license as requested.

See VALIDATION.md for remaining release gates.

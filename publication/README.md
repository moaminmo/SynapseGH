# SynapseGH — reproducible publication example

![Executed example](evidence.png)

The real local embedding fixture retrieves the target API among the top three results for all eight paraphrases; lexical search finds two. This is a small, published test corpus, not a general model-quality claim. Exact API intent is preserved during rank fusion.

## Reproduce the data

Run from the repository root after following its build instructions. The command writes into `publication/`; keep that directory present. Installed SDKs, built native libraries, model weights or Radiance are required only where named.

```powershell
$env:SYNAPSE_EVIDENCE_OUT = 'publication/demo.json'
dotnet run --project integration/EmbeddingSmoke -c Release -- 'C:/models/nomic-embed-text-v1.5.Q4_K_M.gguf'
```

Primary retained data: [demo.json](demo.json). The figure is a rendering of these retained results, not a screenshot of the host application. Fixture inputs are in the linked demo source. Results were recorded locally on Windows x64 on 2026-09-19; they are not remote CI badges.

## Regenerate the figure

```powershell
python -m pip install -r publication/requirements.txt
python publication/render_figure.py
```

The PNG is 1920 × 1080, suitable for README and LinkedIn use; the SVG remains editable. Both use the same data. The data-generation programs assert the fixture results; the renderer reads the retained output.

## Scope

Eight synthetic queries; English embedding model. Optional execution has host permissions and does not establish geometric correctness. Weights are supplied separately.

## Publication assets

- `evidence.png`: prepared social/README image.
- `evidence.svg`: editable vector figure.
- `linkedin.md`: English introduction draft and image description.
- `manifest.json`: SHA-256 identity of the demo source, data and graphics.

These files are prepared assets; no GitHub or LinkedIn publication is implied.

## Demo source

- [integration/EmbeddingSmoke/Program.cs](../integration/EmbeddingSmoke/Program.cs)
- [integration/EmbeddingSmoke/EmbeddingSmoke.csproj](../integration/EmbeddingSmoke/EmbeddingSmoke.csproj)

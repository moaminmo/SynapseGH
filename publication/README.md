# SynapseGH — example

![Executed example](evidence.png)

The real local embedding fixture retrieves the target API among the top three results for all eight paraphrases; lexical search finds two. This is a small, published test corpus, not a general model-quality claim. Exact API intent is preserved during rank fusion.

## Reproduce the data

Run from the repository root after following its build instructions. The command writes into `publication/`; keep that directory present. 

```powershell
$env:SYNAPSE_EVIDENCE_OUT = 'publication/demo.json'
dotnet run --project integration/EmbeddingSmoke -c Release -- 'C:/models/nomic-embed-text-v1.5.Q4_K_M.gguf'
```

Primary retained data: [demo.json](demo.json). The figure is a rendering of these retained results, not a screenshot of the host application. Fixture inputs are in the linked demo source. Recorded locally on Windows x64 (2026-09-19).

## Regenerate the figure

```powershell
python -m pip install -r publication/requirements.txt
python publication/render_figure.py
```

The PNG is 1920 × 1080, suitable for README use; the SVG remains editable. Both use the same data. The data-generation programs assert the fixture results; the renderer reads the retained output.

## Scope

Eight synthetic queries; English embedding model. Optional execution has host permissions and does not establish geometric correctness. Weights are supplied separately.

## Publication assets

- `evidence.png`: prepared social/README image.
- `evidence.svg`: editable vector figure.
- `manifest.json`: SHA-256 identity of the demo source, data and graphics.


## Demo source

- [integration/EmbeddingSmoke/Program.cs](../integration/EmbeddingSmoke/Program.cs)
- [integration/EmbeddingSmoke/EmbeddingSmoke.csproj](../integration/EmbeddingSmoke/EmbeddingSmoke.csproj)

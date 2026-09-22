# Real model and Rhino integration checks

## Executed 2026-09-19

Windows x64, installed Rhino 8.27.25357.11371, .NET 8, LLamaSharp and CPU backend 0.13.0. The separately supplied model was Dolphin3.0-Qwen2.5-3b-Q5_K_M.gguf (2,224,818,144 bytes), SHA-256:

`96076ef91e06e59bf52a45d9541fec72067265b4e2b0d33ba8485c80ce8ee39e`

Both projects link the production model controller. RhinoSmoke also links the production Python executor. No mock replaces inference or RhinoCode.

```powershell
# From the repository root; supply your own licensed model file.
$model = 'C:/models/Dolphin3.0-Qwen2.5-3b-Q5_K_M.gguf'
dotnet run --project integration/GgufSmoke -c Release -- $model
dotnet run --project integration/RhinoSmoke -c Release -- 'C:/Program Files/Rhino 8' $model
```

For a different Rhino install location, also pass `-p:RhinoInstallDirectory=...` before `--`.

RhinoSmoke generated `print(6 * 7)` from the GGUF model. Only the explicitly allowlisted arithmetic expression is accepted before execution. The same production execution path then checks output 42 and an analytical sphere of radius 2: volume 33.51032163838781, within 1e-6 of 32*pi/3. A deliberately raised Python RuntimeError must be reported as failure. The temporary result marker is deleted.

The test found and fixed a real integration defect: the scripting plugin and Python language need explicit initialization before direct RhinoCode SDK execution. The executor now loads the installed plugin, waits for `mcneel.pythonnet.python@3.*` and supplies a typed SourceCode object.

This is a bounded end-to-end fixture, not a model-quality benchmark or complete Grasshopper component lifecycle test. Model reload/removal during generation and all UI combinations need additional acceptance cases. Optional execution retains host permissions, without sandbox, rollback or interruption of native code. Model weights and proprietary SDK binaries are excluded from the source release; model licensing remains separate.

using System;
using System.Threading;
using System.Threading.Tasks;
using Grasshopper.Kernel;
using SynapseGH.Core.Llm;
using SynapseGH.Core.Agent;
using SynapseGH.Core.Canvas;
using SynapseGH.Core.Rag;

namespace SynapseGH.Components
{
    /// <summary>
    /// SynapseGH native Grasshopper component. Orchestrates local LLM loading, 
    /// RAG analysis, canvas selection scanning, and asynchronous self-corrective Python 3 script synthesis.
    /// Supports robust persistent state retention and thread-safe solution scheduling.
    /// </summary>
    public sealed class SynapseGHComponent : GH_Component
    {
        private readonly LocalLlmController _llmController = new();
        private LocalPythonExecutor? _agentExecutor;
        
        private Task<ExecutionResult>? _executionTask;
        private bool _isGenerating;
        private bool _previousTrigger;
        private bool _removed;
        private readonly CancellationTokenSource _lifetime = new();
        private readonly LocalApiSearchEngine _apiSearch = new();
        private readonly LocalEmbeddingSearch _embeddingSearch = new();
        private string _statusMessage = "Idle";

        // Persistent State Retention fields to preserve execution outputs across canvas recalculations
        private string _verifiedCode = "Awaiting trigger...";
        private string _executionLogs = "Engine is idle. Set Trigger (T) to True to execute.";
        private bool _successState = false;

        private const string DefaultSystemPrompt = 
            "You are SynapseGH, an expert AI programming assistant for Rhino 8 and 9.\n" +
            "Your task is to write high-quality, clean, and efficient Python 3 code for RhinoCommon.\n" +
            "Always wrap your Python code in a markdown block starting with ```python and ending with ```.\n" +
            "Import Rhino, Rhino.Geometry, and System as needed.\n" +
            "Do not use obsolete RhinoCommon methods. Use modern .NET 8 compatible APIs.";

        public SynapseGHComponent()
          : base("SynapseGH", "SynapseGH",
              "Asynchronously synthesizes and auto-corrects Python 3 scripts using local offline GGUF models.",
              "SynapseGH", "Cognitive")
        {
            _agentExecutor = new LocalPythonExecutor(_llmController);
            foreach (var type in new[] { typeof(Rhino.Geometry.Curve), typeof(Rhino.Geometry.Brep), typeof(Rhino.Geometry.Mesh), typeof(Rhino.Geometry.Surface) })
                _apiSearch.RegisterPublicMethods(type);
        }

        protected override void RegisterInputParams(GH_InputParamManager pManager)
        {
            pManager.AddTextParameter("Model Path", "M", "The absolute local file path to the quantized GGUF model.", GH_ParamAccess.item);
            pManager.AddTextParameter("User Query", "Q", "Your natural language architectural or coding instruction.", GH_ParamAccess.item);
            pManager.AddTextParameter("System Prompt", "S", "Custom operational instructions for the LLM. Leave blank to use standard CAD prompt.", GH_ParamAccess.item, string.Empty);
            pManager.AddIntegerParameter("Execution Device", "D", "Execution backend: 0 = CPU. This build does not include a GPU backend.", GH_ParamAccess.item, 0);
            pManager.AddBooleanParameter("Trigger", "T", "Set to true to initiate local AI code synthesis.", GH_ParamAccess.item, false);

            pManager.AddBooleanParameter("Execute Generated Code", "E", "Run generated Python in Rhino with your account permissions. Review mode is the default.", GH_ParamAccess.item, false);
            pManager.AddTextParameter("Embedding Model", "EM", "Optional local Nomic Embed Text v1.5 GGUF for hybrid semantic API retrieval. Blank uses lexical retrieval.", GH_ParamAccess.item, string.Empty);
            pManager[6].Optional = true;

            // Mark optional parameters clearly
            pManager[2].Optional = true;
            pManager[3].Optional = true;
        }

        protected override void RegisterOutputParams(GH_OutputParamManager pManager)
        {
            pManager.AddTextParameter("Generated Code", "C", "Generated Python; inspect logs to distinguish review mode from execution.", GH_ParamAccess.item);
            pManager.AddTextParameter("Agent Logs", "L", "Multi-stage compiler trace logs and self-correction cycles.", GH_ParamAccess.item);
            pManager.AddBooleanParameter("Success", "S", "True when requested execution completed without an exception; not a geometry correctness certificate.", GH_ParamAccess.item);
        }

        protected override void SolveInstance(IGH_DataAccess DA)
        {
            // Scenario 1: Background thread is actively running. Lock inputs and update status.
            if (_isGenerating)
            {
                Message = "Generating...";
                DA.SetData(0, _verifiedCode);
                DA.SetData(1, _statusMessage);
                DA.SetData(2, _successState);
                return;
            }

            // Scenario 2: Handle trigger and launch async compute if not already generating
            string modelPath = string.Empty;
            string userQuery = string.Empty;
            string systemPrompt = string.Empty;
            int deviceOption = 0;
            bool trigger = false;
            bool executeGeneratedCode = false;
            string embeddingModel = string.Empty;

            if (!DA.GetData(0, ref modelPath)) return;
            if (!DA.GetData(1, ref userQuery)) return;
            DA.GetData(2, ref systemPrompt);
            DA.GetData(3, ref deviceOption);
            DA.GetData(4, ref trigger);
            DA.GetData(5, ref executeGeneratedCode);
            DA.GetData(6, ref embeddingModel);

            if (string.IsNullOrWhiteSpace(systemPrompt))
            {
                systemPrompt = DefaultSystemPrompt;
            }

            // Map simple device selection option to logical GPU layer configuration values
            // 0 = CPU Only (0 layers), 1 = Full GPU offloading (999 layers)
            if (deviceOption != 0) { AddRuntimeMessage(GH_RuntimeMessageLevel.Error, "This build supports device 0 (CPU) only."); return; }
            int gpuLayers = 0;

            bool risingEdge = trigger && !_previousTrigger;
            _previousTrigger = trigger;
            if (risingEdge && !_isGenerating)
            {
                _isGenerating = true;
                _statusMessage = "Scanning active canvas and loading local LLM model...";
                Message = "Starting...";

                // Update output panels to transition states immediately on trigger frame
                _verifiedCode = "Code synthesis in progress...";
                _executionLogs = _statusMessage;
                _successState = false;

                DA.SetData(0, _verifiedCode);
                DA.SetData(1, _executionLogs);
                DA.SetData(2, _successState);

                // Dynamically scan the active canvas for user selection and generate Context-Aware prompt
                string canvasContextPrompt = CanvasScanner.GetSelectedContextAsPrompt();
                
                // Merge active canvas context into the LLM system operational prompt
                var enhancedSystemPrompt = $"{systemPrompt}\n\n{canvasContextPrompt}\n\n{_apiSearch.BuildPromptContext(userQuery)}";

                // Spawn task on thread-pool to prevent freezing the active Grasshopper canvas UI thread
                _executionTask = Task.Run(async () =>
                {
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(embeddingModel))
                        {
                            string references = await _embeddingSearch.BuildPromptContextAsync(_apiSearch,
                                userQuery, embeddingModel, _lifetime.Token);
                            enhancedSystemPrompt = $"{systemPrompt}\n\n{canvasContextPrompt}\n\n{references}";
                        }
                        // Ensure GGUF model weights are loaded prior to inference (Passing customizable GPU layers)
                        if (!_lifetime.IsCancellationRequested)
                        {
                            await _llmController.LoadModelAsync(modelPath, 4096, gpuLayers);
                        }

                        if (_agentExecutor == null)
                        {
                            _agentExecutor = new LocalPythonExecutor(_llmController);
                        }

                        // Run the self-correcting code generation cycle with the enhanced perception prompt
                        return await _agentExecutor.RunSelfCorrectingAgentAsync(enhancedSystemPrompt, userQuery, 3, cancellationToken: _lifetime.Token, executeGeneratedCode: executeGeneratedCode);
                    }
                    catch (Exception ex)
                    {
                        return new ExecutionResult
                        {
                            IsSuccess = false,
                            FinalCode = string.Empty,
                            ExecutionLogs = $"Fatal Agent Exception: {ex.Message}\n{ex.StackTrace}"
                        };
                    }
                });

                // Set up task continuation to safely notify UI thread upon background compute completion
                _executionTask.ContinueWith(task => Rhino.RhinoApp.InvokeOnUiThread(new Action(() =>
                {
                    if (_removed) return;
                    _isGenerating = false;
                    
                    if (task.Status == TaskStatus.RanToCompletion)
                    {
                        var res = task.Result;
                        _verifiedCode = res.FinalCode;
                        _executionLogs = res.ExecutionLogs;
                        _successState = res.IsSuccess;
                        _statusMessage = res.IsSuccess ? "Executed" : (executeGeneratedCode ? "Failed" : "Review code");
                    }
                    else
                    {
                        _verifiedCode = string.Empty;
                        _executionLogs = "Task execution was abruptly aborted.";
                        _successState = false;
                        _statusMessage = "Aborted";
                    }

                    // CRITICAL NATIVE FIX: Schedules a thread-safe solution on the Grasshopper document canvas.
                    // This prevents re-entrant thread locks and prevents freezing the main Rhino UI thread.
                    var doc = OnPingDocument();
                    if (doc != null)
                    {
                        doc.ScheduleSolution(5, d =>
                        {
                            ExpireSolution(false);
                        });
                    }
                })));
            }
            else
            {
                // Scenario 3: Component is idle. Maintain and output the last successfully generated state
                Message = _isGenerating ? "Generating..." : (_successState ? "Success" : "Idle");
                DA.SetData(0, _verifiedCode);
                DA.SetData(1, _executionLogs);
                DA.SetData(2, _successState);
            }
        }

        public override void RemovedFromDocument(GH_Document document)
        {
            // Ensure memory is completely cleared when user deletes the component from the canvas
            _removed = true;
            _lifetime.Cancel();
            _ = Task.Run(() => _llmController.Dispose());
            base.RemovedFromDocument(document);
        }

        public override Guid ComponentGuid => new Guid("d1b6440c-d78e-4b47-ba24-0cb8bfec2be2");
    }
}

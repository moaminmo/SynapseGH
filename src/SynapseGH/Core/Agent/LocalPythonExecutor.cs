using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Rhino.Runtime.Code;
using Rhino.Runtime.Code.Execution;
using SynapseGH.Core.Llm;

namespace SynapseGH.Core.Agent
{
    /// <summary>
    /// Represents the comprehensive result of a self-corrective Python execution loop.
    /// </summary>
    public sealed class ExecutionResult
    {
        public bool IsSuccess { get; set; }
        public string FinalCode { get; set; } = string.Empty;
        public string ExecutionLogs { get; set; } = string.Empty;
        public int AttemptCount { get; set; }
    }

    /// <summary>
    /// Advanced compiler-in-the-loop agent that programmatically executes Python 3 scripts 
    /// via RhinoCode, catches execution failures, and coordinates LLM self-correction cycles.
    /// </summary>
    public sealed class LocalPythonExecutor
    {
        private readonly LocalLlmController _llmController;

        public LocalPythonExecutor(LocalLlmController llmController)
        {
            _llmController = llmController ?? throw new ArgumentNullException(nameof(llmController));
        }

        /// <summary>
        /// Programmatically executes a Python 3 script using the native, modern RhinoCode platform
        /// introduced in Rhino 8/9.
        /// </summary>
        /// <param name="code">The raw Python 3 source code to execute.</param>
        /// <returns>A tuple indicating success and the formatted stack trace/logs if the script fails.</returns>
        public async Task<(bool Success, string ErrorLog)> ExecutePythonScriptAsync(string code, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(code)) return (false, "No Python code was generated.");
            var completion = new TaskCompletionSource<(bool Success, string ErrorLog)>(TaskCreationOptions.RunContinuationsAsynchronously);
            Rhino.RhinoApp.InvokeOnUiThread(new Action(() =>
            {
                try
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    // Rhino loads scripting languages lazily. Direct SDK calls must
                    // load the installed scripting plugin before language resolution.
                    if (!Rhino.PlugIns.PlugIn.LoadPlugIn(new Guid("c9cba87a-23ce-4f15-a918-97645c05cde7")))
                        throw new InvalidOperationException("The installed Rhino scripting plugin could not be loaded.");
                    // RhinoCode parses language based on Shebang headers. Forced CPython 3 execution.
                    var formattedCode = code.StartsWith("#!") ? code : $"#! python 3\n{code}";

                    var context = new RunContext
                    {
                        AutoApplyParams = true
                    };

                    // Execute script natively in memory via the RhinoCode platform
                    var language = new Rhino.Runtime.Code.Languages.LanguageSpec("mcneel.pythonnet.python", "3.*");
                    RhinoCode.Languages.WaitStatusComplete(language);
                    RhinoCode.RunScript(new SourceCode(language, formattedCode), context);
                    completion.SetResult((true, "Script execution completed; results require review."));
                }
                catch (Exception ex)
                {
                    var errorBuilder = new StringBuilder();
                    errorBuilder.AppendLine($"Runtime Error Intercepted: {ex.Message}");

                    if (ex.InnerException != null)
                    {
                        errorBuilder.AppendLine($"Traceback Details: {ex.InnerException.Message}");
                    }

                    errorBuilder.AppendLine(ex.StackTrace);
                    completion.SetResult((false, errorBuilder.ToString()));
                }
            }));
            return await completion.Task;
        }

        /// <summary>
        /// Executes a multi-stage autonomous self-corrective coding loop. Generates code via local LLM,
        /// compiles natively, intercepts exceptions, feeds traces back to LLM, and self-corrects up to N times.
        /// </summary>
        public async Task<ExecutionResult> RunSelfCorrectingAgentAsync(
            string systemPrompt,
            string userGoal,
            int maxAttempts = 3,
            CancellationToken cancellationToken = default,
            bool executeGeneratedCode = false)
        {
            var result = new ExecutionResult
            {
                IsSuccess = false,
                AttemptCount = 0
            };

            var currentPrompt = userGoal;
            var logsBuilder = new StringBuilder();

            while (result.AttemptCount < maxAttempts)
            {
                cancellationToken.ThrowIfCancellationRequested();
                result.AttemptCount++;
                logsBuilder.AppendLine($"--- Execution Attempt {result.AttemptCount} of {maxAttempts} ---");

                // Step 1: Generate Python code asynchronously from our local model GGUF weights
                var generatedCodeBuilder = new StringBuilder();
                await foreach (var token in _llmController.GenerateTextStreamAsync(systemPrompt, currentPrompt, 0.2f, cancellationToken))
                {
                    generatedCodeBuilder.Append(token);
                }

                var generatedCode = ExtractCodeFromMarkdown(generatedCodeBuilder.ToString());
                logsBuilder.AppendLine($"Code Generated Successfully ({generatedCode.Length} characters).");

                if (!executeGeneratedCode)
                {
                    result.FinalCode = generatedCode;
                    result.ExecutionLogs = logsBuilder.ToString() + "Review mode: generated code has not been executed or verified.";
                    return result;
                }
                cancellationToken.ThrowIfCancellationRequested();
                // Step 2: Compile and test the script natively in memory
                var (success, errorLog) = await ExecutePythonScriptAsync(generatedCode, cancellationToken);

                if (success)
                {
                    logsBuilder.AppendLine("Script execution completed. This does not establish geometric correctness.");
                    result.IsSuccess = true;
                    result.FinalCode = generatedCode;
                    result.ExecutionLogs = logsBuilder.ToString();
                    return result;
                }

                // Step 3: Loop Failure - Intercept trace and construct reflective feedback prompt
                logsBuilder.AppendLine("Compiler verification failed.");
                logsBuilder.AppendLine(errorLog);

                currentPrompt = $"Your previous code failed during execution in Rhino 8. " +
                                $"Please analyze the runtime exception traceback log below and provide a completely corrected version " +
                                $"of the Python script. Ensure you do not repeat the same error.\n\n" +
                                $"[Traceback Log]\n{errorLog}\n\n" +
                                $"[Failed Code]\n{generatedCode}\n\n" +
                                $"Provide only the valid Python 3 script enclosed in markdown ```python code block.";
            }

            result.FinalCode = string.Empty;
            result.ExecutionLogs = logsBuilder.ToString();
            return result;
        }

        /// <summary>
        /// Utility helper to extract clean, execute-ready Python code from Markdown-formatted text responses.
        /// </summary>
        private static string ExtractCodeFromMarkdown(string responseText)
        {
            if (string.IsNullOrWhiteSpace(responseText)) return string.Empty;

            const string marker = "```python";
            int startIndex = responseText.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

            if (startIndex == -1)
            {
                // Fallback in case LLM outputs code without formatting markdown blocks
                return responseText.Trim();
            }

            startIndex += marker.Length;
            int endIndex = responseText.IndexOf("```", startIndex, StringComparison.OrdinalIgnoreCase);

            if (endIndex == -1)
            {
                return responseText.Substring(startIndex).Trim();
            }

            return responseText.Substring(startIndex, endIndex - startIndex).Trim();
        }
    }
}

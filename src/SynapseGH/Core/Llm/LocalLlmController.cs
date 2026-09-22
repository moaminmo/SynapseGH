using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using LLama;
using LLama.Common;

namespace SynapseGH.Core.Llm
{
    /// <summary>
    /// Manages offline, quantized GGUF Large Language Model operations in a thread-safe manner.
    /// Handles model loading, resource deallocation, and asynchronous inference.
    /// Optimized for CPU thread safety, prevents active OpenMP spinning and memory-map locks.
    /// </summary>
    public sealed class LocalLlmController : IDisposable
    {
        private LLamaWeights? _weights;
        private LLamaContext? _context;
        private InteractiveExecutor? _executor;
        private bool _isDisposed;
        private string? _loadedPath;
        private uint _loadedContextSize;
        private int _loadedGpuLayers;
        private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Gets a value indicating whether the local language model is loaded and ready for inference.
        /// </summary>
        public bool IsModelLoaded => _weights != null && _context != null;

        /// <summary>
        /// Asynchronously loads a quantized GGUF model from the specified local file path.
        /// The packaged runtime uses the CPU backend.
        /// </summary>
        /// <param name="modelPath">The absolute path to the local GGUF model file.</param>
        /// <param name="contextSize">The maximum token window size (e.g., 4096 tokens).</param>
        /// <param name="gpuLayerCount">Number of layers to offload to the GPU (0 for CPU, 16-32+ for GPU offload).</param>
        /// <returns>A task representing the asynchronous load operation, returning true if successful.</returns>
        public async Task<bool> LoadModelAsync(string modelPath, uint contextSize = 4096, int gpuLayerCount = 0)
        {
            modelPath = Path.GetFullPath(modelPath);
            if (gpuLayerCount != 0) throw new NotSupportedException("This distribution includes the CPU backend only.");
            if (!File.Exists(modelPath))
            {
                throw new FileNotFoundException("The specified local GGUF model path does not exist.", modelPath);
            }

            await _lock.WaitAsync();
            try
            {
                if (_isDisposed) throw new ObjectDisposedException(nameof(LocalLlmController));
                if (IsModelLoaded && string.Equals(_loadedPath, modelPath, StringComparison.OrdinalIgnoreCase)
                    && _loadedContextSize == contextSize && _loadedGpuLayers == gpuLayerCount) return true;
                // Free existing memory before loading a new model to prevent VRAM/RAM exhaustion
                DisposeModelResources();

                // Reserve roughly half of the logical processors for inference.
                int optimalThreads = Math.Max(1, Environment.ProcessorCount / 2);

                // Prevent OpenMP from spinning and consuming 100% CPU cycles on busy-waiting (Active Spinning).
                Environment.SetEnvironmentVariable("OMP_WAIT_POLICY", "PASSIVE");
                Environment.SetEnvironmentVariable("OMP_NUM_THREADS", optimalThreads.ToString());

                var parameters = new ModelParams(modelPath)
                {
                    ContextSize = contextSize,
                    GpuLayerCount = gpuLayerCount, // Manually configured by the user via Grasshopper input parameter
                    Threads = (uint)optimalThreads, // Explicitly cast to uint to resolve compile error CS0266
                    Seed = 1337,

                    // Keep weights in allocated memory rather than a file mapping.
                    UseMemorymap = false
                };

                // Load weights and context asynchronously to prevent freezing the Grasshopper UI thread
                _weights = await Task.Run(() => LLamaWeights.LoadFromFile(parameters));
                _context = await Task.Run(() => _weights.CreateContext(parameters));
                _executor = new InteractiveExecutor(_context);

                _loadedPath = modelPath; _loadedContextSize = contextSize; _loadedGpuLayers = gpuLayerCount;
                return true;
            }
            catch (Exception)
            {
                DisposeModelResources();
                throw;
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// Generates a streaming text output from the model based on the provided prompt and system context.
        /// </summary>
        /// <param name="systemPrompt">The operational system instructions for the LLM.</param>
        /// <param name="userPrompt">The user input query.</param>
        /// <param name="temperature">Controls output randomness. Lower values are more deterministic.</param>
        /// <param name="cancellationToken">Token to monitor for cancellation requests from the Grasshopper canvas.</param>
        /// <returns>An asynchronous stream of text tokens as they are generated.</returns>
        public async IAsyncEnumerable<string> GenerateTextStreamAsync(
            string systemPrompt,
            string userPrompt,
            float temperature = 0.2f,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await _lock.WaitAsync(cancellationToken);
            try
            {
                if (_isDisposed) throw new ObjectDisposedException(nameof(LocalLlmController));
                if (!IsModelLoaded || _executor == null)
                {
                    throw new InvalidOperationException("The LLM engine must be loaded prior to initiating text generation.");
                }

                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 2048,
                    Temperature = temperature,
                    AntiPrompts = new[] { "User:" }
                };

                var chatHistory = new ChatHistory();
                chatHistory.AddMessage(AuthorRole.System, systemPrompt);

                var session = new ChatSession(_executor, chatHistory);

                var userMessage = new ChatHistory.Message(AuthorRole.User, userPrompt);

                // Utilizing the correct signature matching ChatSession.ChatAsync(ChatHistory.Message, IInferenceParams, CancellationToken)
                await foreach (var token in session.ChatAsync(userMessage, inferenceParams, cancellationToken).ConfigureAwait(false))
                {
                    yield return token;
                }
            }
            finally { _lock.Release(); }
        }

        /// <summary>
        /// Releases all loaded model weights and context resources from RAM and VRAM.
        /// </summary>
        private void DisposeModelResources()
        {
            _context?.Dispose();
            _weights?.Dispose();

            _loadedPath = null;
            _context = null;
            _weights = null;
            _executor = null;
        }

        /// <summary>
        /// Disposes of the resources used by the LocalLlmController instance.
        /// </summary>
        public void Dispose()
        {
            if (_isDisposed) return;

            _lock.Wait();
            try
            {
                if (_isDisposed) return;
                DisposeModelResources();
                _isDisposed = true;
            }
            finally { _lock.Release(); }
        }
    }
}
using System.Text;
using SynapseGH.Core.Llm;

if (args.Length != 1) throw new ArgumentException("Pass the path to a local licensed GGUF text model.");
using var controller = new LocalLlmController();
Console.WriteLine("STAGE: loading real GGUF model");
await controller.LoadModelAsync(args[0], contextSize: 2048);
if (!controller.IsModelLoaded) throw new Exception("Model was not loaded");
Console.WriteLine("STAGE: CPU generation");
using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
var text = new StringBuilder();
await foreach (var token in controller.GenerateTextStreamAsync(
    "You write short Python code. Answer only with one Python statement. No explanations.",
    "Write one Python print statement that prints the result of 6 multiplied by 7.",
    0.0f, timeout.Token))
{
    text.Append(token);
    if (text.Length > 400) break;
}
if (text.Length == 0 || !text.ToString().Contains("print")) throw new Exception("No Python print statement was generated: " + text);
Console.WriteLine("GENERATED: " + text);
Console.WriteLine("PASS: production GGUF load and CPU streaming generation. Generated code has not been executed.");

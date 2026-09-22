using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SynapseGH.Core.Llm;
using SynapseGH.Core.Agent;

internal static class Program
{
    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern bool SetDllDirectory(string path);
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Rhino installation and local GGUF path required");
        string system = Path.Combine(Path.GetFullPath(args[0]), "System");
        Environment.SetEnvironmentVariable("PATH", system + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"));
        if (!SetDllDirectory(system)) throw new InvalidOperationException("Cannot set native search directory");
        AssemblyLoadContext.Default.Resolving += (_, name) =>
        {
            foreach (string dir in new[] { Path.Combine(system, "netcore"), system })
            {
                string p = Path.Combine(dir, name.Name + ".dll");
                if (File.Exists(p)) return AssemblyLoadContext.Default.LoadFromAssemblyPath(p);
            }
            return null;
        };
        return Run(Path.GetFullPath(args[1]));
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Run(string model)
    {
        Console.WriteLine("STAGE: RhinoCore startup");
        using var core = new Rhino.Runtime.InProcess.RhinoCore(new[] { "/netcore", "/nosplash", "/notemplate" }, Rhino.Runtime.InProcess.WindowStyle.NoWindow);
        Console.WriteLine("STAGE: generating with production controller");
        var task = Task.Run(() => Test(model));
        var limit = DateTime.UtcNow.AddMinutes(8);
        while (!task.IsCompleted)
        {
            System.Windows.Forms.Application.DoEvents();
            core.DoEvents();
            if (DateTime.UtcNow > limit) throw new TimeoutException("Rhino/GGUF test exceeded eight minutes");
            Thread.Sleep(10);
        }
        task.GetAwaiter().GetResult();
        return 0;
    }
    private static async Task Test(string model)
    {
        using var llm = new LocalLlmController();
        await llm.LoadModelAsync(model, 2048);
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(4));
        var generated = new StringBuilder();
        await foreach (var token in llm.GenerateTextStreamAsync("Return one Python print statement only, enclosed in a python code fence.", "Print the result of 6 multiplied by 7.", 0, timeout.Token))
        {
            generated.Append(token);
            if (Regex.IsMatch(generated.ToString(), @"```python\s*.*?```", RegexOptions.Singleline)) break;
            if (generated.Length > 500) break;
        }
        string text = generated.ToString();
        var match = Regex.Match(text, @"```python\s*(.*?)```", RegexOptions.Singleline);
        string code = (match.Success ? match.Groups[1].Value : text).Trim();
        Console.WriteLine("GENERATED: " + code);
        // This test executes only the expected arithmetic statement, never arbitrary model output.
        if (!Regex.IsMatch(code, @"^print\(\s*(6\s*\*\s*7|42)\s*\)$")) throw new Exception("Generated statement did not match the test contract");
        string marker = Path.Combine(Path.GetTempPath(), "synapse-e2e-" + Guid.NewGuid() + ".json");
        var executor = new LocalPythonExecutor(llm);
        try
        {
            string script = "import Rhino, math, json\nvalues=[]\nexec(" + JsonSerializer.Serialize(code) + ", {'print': lambda x: values.append(x)})\nassert values == [42]\nbrep=Rhino.Geometry.Sphere(Rhino.Geometry.Point3d.Origin,2.0).ToBrep()\nvolume=Rhino.Geometry.VolumeMassProperties.Compute(brep).Volume\nassert abs(volume-32*math.pi/3)<1e-6\nwith open(" + JsonSerializer.Serialize(marker) + ",'w') as f: json.dump({'value':values[0],'volume':volume},f)\n";
            Console.WriteLine("STAGE: execute generated arithmetic and analytical Rhino geometry");
            var result = await executor.ExecutePythonScriptAsync(script, timeout.Token);
            if (!result.Success || !File.Exists(marker)) throw new Exception("Rhino execution failed: " + result.ErrorLog);
            Console.WriteLine("RESULT: " + File.ReadAllText(marker));
            var failure = await executor.ExecutePythonScriptAsync("raise RuntimeError('EXPECTED_SMOKE_ERROR')", timeout.Token);
            if (failure.Success) throw new Exception("RhinoCode error was falsely reported as success");
            Console.WriteLine("PASS: real GGUF -> generated Python -> RhinoCode -> verified arithmetic and sphere volume; runtime error reported as failure.");
        }
        finally { if (File.Exists(marker)) File.Delete(marker); }
    }
}

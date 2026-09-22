using SynapseGH.Core.Rag;

if(args.Length < 1) throw new ArgumentException("Supply a local Nomic Embed Text v1.5 GGUF; optional RhinoCommon assembly path.");
var index = new LocalApiSearchEngine();
var cases = new[] {
    ("BooleanDifference", "Subtract overlapping volumes from solid geometry", "remove material occupied by another object"),
    ("CreateFromLoft", "Construct a surface through cross-section curves", "connect a sequence of profiles into a skin"),
    ("AreaMassProperties", "Compute enclosed surface area and centroid", "measure how much sheet material a shape needs"),
    ("VolumeMassProperties", "Compute enclosed solid volume and center of mass", "find the capacity of a sealed vessel"),
    ("ClosestPoint", "Find the location nearest to a given point on a curve", "project a position onto its nearest place along a path"),
    ("CreateFilletEdges", "Round sharp edges with a circular blend of specified radius", "soften the corners of a box"),
    ("CreateContourCurves", "Slice a solid with evenly spaced parallel planes", "produce stacked horizontal cross sections"),
    ("MeshReduce", "Simplify a triangle mesh to a lower face count", "make a polygon model lighter while retaining its form")
};
foreach(var row in cases) index.RegisterApi(new RhinoApiSchema {
    Namespace="Rhino.Geometry", ClassName="Geometry", MethodName=row.Item1,
    Signature=row.Item1+"(...)", Description=row.Item2
});
var search = new LocalEmbeddingSearch();
int lexicalHits=0, hybridHits=0;
var evidenceRows=new List<object>();
foreach(var row in cases) {
    bool lexicalFound=index.Search(row.Item3,3).Any(x=>x.MethodName==row.Item1);
    if(lexicalFound) lexicalHits++;
    string context=await search.BuildPromptContextAsync(index,row.Item3,args[0],maxResults:3);
    bool found=context.Contains(row.Item1+"(...)",StringComparison.Ordinal);
    if(found)hybridHits++;
    evidenceRows.Add(new {method=row.Item1,query=row.Item3,lexical_hit_at_3=lexicalFound,hybrid_hit_at_3=found,context});
    Console.WriteLine($"{row.Item1}: hybrid hit@3={found}");
}
Console.WriteLine($"RESULT: lexical recall@3={lexicalHits}/{cases.Length}; hybrid recall@3={hybridHits}/{cases.Length}");
if(hybridHits<6 || hybridHits<lexicalHits)throw new Exception("Semantic fixture acceptance failed.");
using var cancelled=new CancellationTokenSource();cancelled.Cancel();
try { await search.BuildPromptContextAsync(index,"test",args[0],cancelled.Token);throw new Exception("Cancellation ignored"); }
catch(OperationCanceledException) { }
Console.WriteLine("PASS: real offline embeddings, bounded hybrid retrieval evaluation and cancellation. Small synthetic corpus; not a broad quality benchmark.");
string? evidencePath=Environment.GetEnvironmentVariable("SYNAPSE_EVIDENCE_OUT");
if(!string.IsNullOrWhiteSpace(evidencePath)) {
    using var modelFile=File.OpenRead(args[0]);
    string modelHash=Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(modelFile));
    File.WriteAllText(evidencePath,System.Text.Json.JsonSerializer.Serialize(new {
        fixture="Eight synthetic API paraphrases; real local model; no general quality claim",
        model=Path.GetFileName(args[0]),model_sha256=modelHash,lexical_hits=lexicalHits,hybrid_hits=hybridHits,total=cases.Length,rows=evidenceRows
    },new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
}
if(args.Length > 1) {
    var assembly=System.Reflection.Assembly.LoadFrom(Path.GetFullPath(args[1]));
    var installedIndex=new LocalApiSearchEngine();
    foreach(string type in new[]{"Rhino.Geometry.Brep","Rhino.Geometry.Curve","Rhino.Geometry.Mesh"})
        installedIndex.RegisterPublicMethods(assembly.GetType(type,true)!);
    string references=await new LocalEmbeddingSearch().BuildPromptContextAsync(installedIndex,
        "subtract one closed solid from another",args[0]);
    if(!references.Contains("CreateBooleanDifference",StringComparison.Ordinal))
        throw new Exception("Installed Rhino API retrieval failed");
    Console.WriteLine($"PASS: installed Rhino SDK corpus ({installedIndex.Snapshot().Length} signatures), actual BooleanDifference retrieved.");
}

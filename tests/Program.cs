using SynapseGH.Core.Rag;
var engine=new LocalApiSearchEngine();
engine.RegisterApi(new RhinoApiSchema {ClassName="Brep", MethodName="BooleanDifference", Description="Subtract two solids"});
engine.RegisterApi(new RhinoApiSchema {ClassName="Curve", MethodName="Join", Description="Combine curves"});
if(engine.Search("subtract").First().MethodName!="BooleanDifference") throw new Exception("Synonym retrieval failed");
if(engine.Search("  ").Any()) throw new Exception("Blank query returned a result");
if(engine.Search("combine",0).Any()) throw new Exception("Result limit ignored");
Console.WriteLine("PASS: synonym retrieval, empty query, result limit (3 checks)");

engine.RegisterPublicMethods(typeof(string));
var context = engine.BuildPromptContext("Substring");
if (!context.Contains("Substring") || !context.Contains("System.String")) throw new Exception("Retrieved signatures missing from prompt");
if (engine.BuildPromptContext("  ") != "") throw new Exception("Empty retrieval must not invent context");
Console.WriteLine("PASS: reflection index and prompt integration (2 checks)");

var exact=new LocalApiSearchEngine();
exact.RegisterApi(new RhinoApiSchema {MethodName="CreateBooleanDifference"});
exact.RegisterApi(new RhinoApiSchema {MethodName="CreateBooleanUnion"});
if(exact.ExactMethodMatches("subtract one solid from another").Single().MethodName!="CreateBooleanDifference")
    throw new Exception("Exact API intent must survive semantic fusion");
Console.WriteLine("PASS: exact method intent preserves BooleanDifference during hybrid fusion (1 check)");

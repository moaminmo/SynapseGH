using System;
using System.Collections.Generic;
using System.Text;
using Grasshopper;
using Grasshopper.Kernel;

namespace SynapseGH.Core.Canvas
{
    /// <summary>
    /// Represents the schema of a selected component on the active canvas, 
    /// mapped dynamically for LLM context injection.
    /// </summary>
    public sealed class SelectedComponentSchema
    {
        public string InstanceGuid { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public List<string> Inputs { get; set; } = new();
        public List<string> Outputs { get; set; } = new();
    }

    /// <summary>
    /// Advanced perception engine that scans the active Grasshopper document, 
    /// serializes user selections, and extracts parameter topologies for Context-Aware AI reasoning.
    /// </summary>
    public sealed class CanvasScanner
    {
        /// <summary>
        /// Analyzes the active Grasshopper document selection and formats 
        /// the topological context into a highly structured prompt schema for the LLM.
        /// </summary>
        public static string GetSelectedContextAsPrompt()
        {
            var doc = Instances.ActiveCanvas?.Document;
            if (doc == null) return string.Empty;

            var selectedObjects = doc.SelectedObjects();
            if (selectedObjects == null || selectedObjects.Count == 0)
            {
                return "No existing components are currently selected on the canvas.";
            }

            var schemas = new List<SelectedComponentSchema>();

            foreach (var docObj in selectedObjects)
            {
                if (docObj is IGH_Component component)
                {
                    var schema = new SelectedComponentSchema
                    {
                        InstanceGuid = component.InstanceGuid.ToString(),
                        Name = component.Name
                    };

                    foreach (var input in component.Params.Input)
                    {
                        schema.Inputs.Add(input.Name);
                    }

                    foreach (var output in component.Params.Output)
                    {
                        schema.Outputs.Add(output.Name);
                    }

                    schemas.Add(schema);
                }
                else if (docObj is IGH_Param param)
                {
                    var schema = new SelectedComponentSchema
                    {
                        InstanceGuid = param.InstanceGuid.ToString(),
                        Name = param.Name
                    };
                    
                    // Parameters only have a single logical output to wire from
                    schema.Outputs.Add(param.Name);
                    schemas.Add(schema);
                }
            }

            if (schemas.Count == 0) return string.Empty;

            var sb = new StringBuilder();
            sb.AppendLine("### Active Canvas Context (Selected Components on User's Screen) ###");
            sb.AppendLine("The user has currently selected the following components on their Grasshopper canvas.");
            sb.AppendLine("You can reference their IDs (InstanceGuid) and connect your generated components to their inputs/outputs if requested.");
            sb.AppendLine();

            foreach (var schema in schemas)
            {
                sb.AppendLine($"- Component/Param Name: '{schema.Name}'");
                sb.AppendLine($"  Instance ID: '{schema.InstanceGuid}'");
                if (schema.Inputs.Count > 0)
                    sb.AppendLine($"  Available Inputs: [{string.Join(", ", schema.Inputs)}]");
                if (schema.Outputs.Count > 0)
                    sb.AppendLine($"  Available Outputs: [{string.Join(", ", schema.Outputs)}]");
                sb.AppendLine();
            }

            return sb.ToString();
        }
    }
}
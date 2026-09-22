using System;
using System.Drawing;
using Grasshopper.Kernel;

namespace SynapseGH
{
    /// <summary>
    /// Defines the assembly metadata for the SynapseGH Grasshopper plugin.
    /// This metadata is registered natively by the Grasshopper components engine upon loading.
    /// </summary>
    public class SynapseGHInfo : GH_AssemblyInfo
    {
        /// <summary>
        /// Gets the human-readable name of the Grasshopper plugin.
        /// </summary>
        public override string Name => "SynapseGH";

        /// <summary>
        /// Gets the representative icon of the plugin assembly (24x24 pixels).
        /// Returns null to fall back to the default Grasshopper plugin icon.
        /// </summary>
        public override Bitmap? Icon => null;

        /// <summary>
        /// Gets a brief description of the plugin's core capabilities.
        /// </summary>
        public override string Description => "Offline AI agent suite featuring RAG, code compilation, and canvas automation for Rhino 8 and 9.";

        /// <summary>
        /// Gets the unique identifier for this plugin assembly.
        /// This ID must remain constant across all releases to ensure backward compatibility.
        /// </summary>
        public override Guid Id => new Guid("e1069871-ef62-43e8-8a8f-2877bc954e7a");

        /// <summary>
        /// Gets the name of the author or development group.
        /// </summary>
        public override string AuthorName => "SynapseGH Open-Source Community";

        /// <summary>
        /// Gets the contact details or website link for the author.
        /// </summary>
        public override string AuthorContact => "https://github.com/moaminmo/SynapseGH";
    }
}
# SynapseGH — LinkedIn draft

## Post

SynapseGH connects local language models to a review-first Rhino/Grasshopper workflow.

The implementation combines real SDK signatures, lexical retrieval and optional local Nomic embeddings. Rank fusion preserves exact API intent, and generated Python can be reviewed before optional RhinoCode execution.

The attached result comes from real GGUF inference on a published eight-query fixture: hybrid retrieval found the intended API in the top three for 8/8 queries, versus 2/8 for lexical search. The corpus and reproduction steps are included so the scope of that result is visible.

A separate end-to-end check exercised generated arithmetic, analytical Rhino geometry and runtime-error reporting. This is local assistance with explicit execution boundaries—not a guarantee that arbitrary generated geometry is correct.

#LocalAI #Rhino3D #Grasshopper3D #ResearchSoftware

## Image

Attach `evidence.png` as the main image.

**Alt text:** The real local embedding fixture retrieves the target API among the top three results for all eight paraphrases; lexical search finds two. This is a small, published test corpus, not a general model-quality claim. Exact API intent is preserved during rank fusion.

**Posting note:** Add the actual repository link after the repository has been created. No URL or release DOI has been invented.

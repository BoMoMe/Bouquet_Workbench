using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal sealed class SpiderSettings
    {
        public SpiderSolutionMode solutionMode = SpiderSolutionMode.ExactCutOrder;
        // Compatibility for existing validation callers; Unity serializes the dropdown.
        public bool requireUniqueSolution { get => solutionMode != SpiderSolutionMode.LegacyMultipleSolutions; set { if(!value)solutionMode=SpiderSolutionMode.LegacyMultipleSolutions;else if(solutionMode==SpiderSolutionMode.LegacyMultipleSolutions)solutionMode=SpiderSolutionMode.ExactCutOrder; } }
        public int minimumTypes = 5, maximumTypes = 6;
        public int maximumFlowersPerType = 8;
        public int minimumCuts = 10, maximumCuts = 11;
        public int easyMinimumDepth = 3, easyMaximumDepth = 5;
        public int mediumMinimumDepth = 5, mediumMaximumDepth = 6;
        public int hardMinimumDepth = 6, hardMaximumDepth = 7;
        public int constructionNodeLimit = 200000;
    }

    // Reverse construction with pairs/triples and repeated flower-type cycles.
    // Strict mode builds one dependency spine and proves a single complete cut order.
    // Independent-order and legacy modes retain branching webs and tier depth ranges.
}

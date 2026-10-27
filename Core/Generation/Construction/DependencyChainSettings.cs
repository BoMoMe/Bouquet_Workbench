using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal sealed class DependencyChainSettings
    {
        public int easyMinimum = 3, easyMaximum = 5;
        public int mediumMinimum = 6, mediumMaximum = 7;
        public int hardMinimum = 8, hardMaximum = 8;
        public int constructionNodeLimit = 100000;
    }

    // Explicit construction, not difficulty selection from random boards.
    // Every unfinished chain group has exactly one hole. The next group occupies that hole
    // and creates a new one. The final group closes the chain; independent cuts fill the rest.
}

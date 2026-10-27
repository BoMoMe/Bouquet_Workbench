using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal sealed class Cut
    {
        public int Start, End;
        public Cut(int start, int end) { Start = start; End = end; }
    }
}

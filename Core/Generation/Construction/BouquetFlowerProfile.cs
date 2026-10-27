using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    [Serializable]
    internal class BouquetFlowerProfile
    {
        public string name;
        public string[] tags = new string[0];
        public bool Has(string tag) => Array.IndexOf(tags ?? new string[0], tag) >= 0;
    }
}

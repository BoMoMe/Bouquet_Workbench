using System;
using System.Collections.Generic;
using System.Threading;

namespace Bomome.Bouquet.Generation.Construction
{
    internal static class BouquetBoardExperiments
    {
        public const int Revision = 2;
        public const int Size = 5;
        public static string Name(BouquetBoardAlgorithm algorithm) => algorithm == BouquetBoardAlgorithm.InterlockWeave ? "Weave" : algorithm == BouquetBoardAlgorithm.SolvableShuffle ? "Shuffle" : algorithm == BouquetBoardAlgorithm.PrebuiltScreenshots ? "Prebuilt" : algorithm == BouquetBoardAlgorithm.Dependency ? "Dependency" : "Spider";
        public static BouquetDifficulty Difficulty(int number)
        {
            switch ((Math.Max(1, number) - 1) % 3)
            {
                case 0: return BouquetDifficulty.Easy;
                case 1: return BouquetDifficulty.Medium;
                default: return BouquetDifficulty.Hard;
            }
        }
        public static IBouquetBoardAlgorithm CreateAlgorithm(BouquetBoardAlgorithm algorithm)
        {
            switch (algorithm)
            {
                case BouquetBoardAlgorithm.InterlockWeave: return new InterlockWeaveAlgorithm();
                case BouquetBoardAlgorithm.SolvableShuffle: return new SolvableShuffleAlgorithm();
                case BouquetBoardAlgorithm.PrebuiltScreenshots: return new ScreenshotBoardsAlgorithm();
                case BouquetBoardAlgorithm.Dependency: return new DependencyBoardAlgorithm();
                case BouquetBoardAlgorithm.Spider: return new SpiderBoardAlgorithm();
                default: throw new ArgumentOutOfRangeException(nameof(algorithm));
            }
        }
        public static BouquetLevel Generate(int number, BouquetExperimentParameters settings,
            BouquetFlowerProfile[] catalog = null, CancellationToken cancellation = default(CancellationToken), DependencyChainSettings dependency = null, SpiderSettings spider = null)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            number = Math.Max(1, number);
            int availableTypes = catalog == null ? Size * Size : catalog.Length;
            if (availableTypes == 0) throw new ArgumentException("The flower catalog must not be empty.", nameof(catalog));
            if (settings.algorithm == BouquetBoardAlgorithm.PrebuiltScreenshots)
            {
                var source = new ScreenshotBoardsAlgorithm();
                var board = source.CreateCandidate(number, null, 500000, cancellation);
                source.ApplyFlowers(board, catalog);
                if (!BouquetGenerator.Verify(board)) throw new InvalidOperationException("Invalid screenshot board certificate.");
                return board;
            }
            if (settings.profile == BouquetGenerationProfile.FreeFlow)
                return GenerateFreeFlow(number, settings, catalog, availableTypes, cancellation, dependency, spider);
            if (settings.algorithm == BouquetBoardAlgorithm.Dependency)
            {
                var constructor = new DependencyBoardAlgorithm(dependency);
                var constructionRandom = new Random(unchecked(settings.seed + number * 7919));
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    var candidate = constructor.CreateCandidate(number, constructionRandom, 0, cancellation, availableTypes);
                    if (candidate != null) return Present(candidate, number, settings.seed, catalog);
                }
                throw new InvalidOperationException("Could not construct the requested dependency chain within the search budget.");
            }
            var tier = Difficulty(number);
            var algorithm = settings.algorithm == BouquetBoardAlgorithm.Spider ? new SpiderBoardAlgorithm(spider) : CreateAlgorithm(settings.algorithm);
            // A cycle shares a candidate pool: Easy/Medium/Hard select its low/middle/high pressure boards.
            // Each tier gets an independent rotation/reflection and palette below.
            int cycle = (number - 1) / 3;
            var random = new Random(unchecked(settings.seed + cycle * 104729 + (int)settings.algorithm * 7919));
            var pool = new List<KeyValuePair<BouquetLevel, BouquetBoardMetrics>>();
            var seen = new HashSet<string>();
            int limit = Math.Max(1000, Math.Min(500000, settings.searchNodeLimit));
            for (int i = 0; i < Math.Max(6, Math.Min(256, settings.candidates)); i++)
            {
                cancellation.ThrowIfCancellationRequested();
                var candidate = algorithm.CreateCandidate(number, random, limit, cancellation, availableTypes);
                if (candidate == null || !seen.Add(string.Join(",", candidate.Cells))) continue;
                var metrics = Analyze(candidate, limit, cancellation);
                if (metrics != null) pool.Add(new KeyValuePair<BouquetLevel, BouquetBoardMetrics>(candidate, metrics));
                if (settings.algorithm == BouquetBoardAlgorithm.Spider && (spider == null || spider.requireUniqueSolution) && pool.Count >= 3) break;
            }
            // A certified row-group construction still goes through the same verifier.
            if (pool.Count == 0)
            {
                if (settings.algorithm == BouquetBoardAlgorithm.Spider)
                    throw new InvalidOperationException("Spider could not prove a board meeting its constraints within the configured budget. Increase the construction budget or retry; no ambiguous board was returned.");
                var fallback = SolvableShuffleAlgorithm.RowGroups(random, availableTypes);
                pool.Add(new KeyValuePair<BouquetLevel, BouquetBoardMetrics>(fallback, Analyze(fallback, 500000, cancellation)));
            }
            pool.Sort((a, b) => {
                int order = a.Value.Pressure.CompareTo(b.Value.Pressure);
                return order != 0 ? order : string.CompareOrdinal(string.Join(",", a.Key.Cells), string.Join(",", b.Key.Cells));
            });
            int index = tier == BouquetDifficulty.Easy ? 0 : tier == BouquetDifficulty.Medium ? pool.Count / 2 : pool.Count - 1;
            var chosen = pool[index].Key;
            chosen.Number = number;
            chosen.Difficulty = tier;
            chosen.Theme = Name(settings.algorithm);
            chosen.Dependencies = pool[index].Value.BlockedGroups;
            return Present(chosen, number, settings.seed, catalog);
        }
        static BouquetLevel GenerateFreeFlow(int number, BouquetExperimentParameters settings,
            BouquetFlowerProfile[] catalog, int availableTypes, CancellationToken cancellation,
            DependencyChainSettings dependency, SpiderSettings spider)
        {
            IBouquetBoardAlgorithm algorithm = settings.algorithm == BouquetBoardAlgorithm.Spider
                ? new SpiderBoardAlgorithm(spider,true)
                : settings.algorithm == BouquetBoardAlgorithm.Dependency
                    ? new DependencyBoardAlgorithm(dependency,true) : CreateAlgorithm(settings.algorithm);
            var random=new Random(unchecked(settings.seed+number*104729+(int)settings.algorithm*7919));
            int limit=Math.Max(1000,Math.Min(500000,settings.searchNodeLimit));
            for(int attempt=0;attempt<Math.Max(6,Math.Min(256,settings.candidates));attempt++)
            {
                cancellation.ThrowIfCancellationRequested();
                var candidate=algorithm.CreateCandidate(number,random,limit,cancellation,availableTypes);
                if(candidate==null)continue;
                // No metric pool, pressure sorting, tier-depth target or difficulty acceptance filter.
                if(!BouquetGenerator.Verify(candidate))throw new InvalidOperationException("Free Flow received an invalid generator certificate.");
                candidate.Number=number;candidate.FreeFlow=true;candidate.Difficulty=BouquetDifficulty.Regular;
                candidate.Theme=Name(settings.algorithm);
                return Present(candidate,number,settings.seed,catalog);
            }
            throw new InvalidOperationException("Free Flow could not construct a board meeting the generator rules within its budget. No uncertified fallback was returned.");
        }
        internal static BouquetLevel Present(BouquetLevel chosen, int number, int seed, BouquetFlowerProfile[] catalog, int expectedFlowers = 25)
        {
            var presentation = new Random(unchecked(seed + number * 3571));
            Transform(chosen, presentation.Next(8));
            var palette = chosen.Theme == "Spider" && catalog != null ? SpiderPalette(catalog, chosen.Cells, presentation) : Palette(catalog, presentation);
            for (int i = 0; i < chosen.Cells.Length; i++) if (chosen.Cells[i] > 0) chosen.Cells[i] = palette[chosen.Cells[i] - 1];
            if (chosen.Size != Size || chosen.FlowerCount != expectedFlowers || !BouquetGenerator.Verify(chosen))
                throw new InvalidOperationException("Experiment generator returned an invalid board.");
            return chosen;
        }
        // All identities remain eligible; Spider prefers distinct, separated color families.
        static int[] Palette(BouquetFlowerProfile[] catalog, Random random,bool separateColors=false)
        {
            var ids = new List<int>();
            for (int i = 1; i <= (catalog == null ? Size * Size : catalog.Length); i++) ids.Add(i);
            Shuffle(ids, random);
            var whites=new List<int>();
            // White blooms have poor contrast on pale tiles. Keep them as occasional accents.
            // Postpone identities only: construction, cut groups and solutions stay unchanged.
            if(catalog!=null){
                int colorful=0;foreach(int id in ids)if(!catalog[id-1].Has("white"))colorful++;
                if(colorful>=6 && random.NextDouble()>=.15){
                    for(int i=ids.Count-1;i>=0;i--)if(catalog[ids[i]-1].Has("white")){whites.Add(ids[i]);ids.RemoveAt(i);}
                    whites.Reverse();
                }
            }
            if(!separateColors || catalog==null){ids.AddRange(whites);return ids.ToArray();}
            var families=new Dictionary<string,List<int>>();
            foreach(int id in ids){string color=BouquetThemes.ColorOf(catalog[id-1]);if(!families.ContainsKey(color))families[color]=new List<int>();families[color].Add(id);}
            var pending=new List<string>(families.Keys);Shuffle(pending,random);
            var chosen=new List<string>();var result=new List<int>();
            while(pending.Count>0){
                int best=0;double bestScore=-1;
                for(int i=0;i<pending.Count;i++){
                    double score=double.MaxValue;
                    foreach(string color in chosen)score=Math.Min(score,ColorDistance(pending[i],color));
                    if(score>bestScore){best=i;bestScore=score;}
                }
                string next=pending[best];pending.RemoveAt(best);chosen.Add(next);result.Add(families[next][0]);
            }
            // Similar shades are used only after available distinct families are exhausted.
            foreach(int id in ids)if(!result.Contains(id))result.Add(id);
            result.AddRange(whites);
            return result.ToArray();
        }
        // Optimize the entire visible palette rather than accepting the first greedy
        // family ordering. Then separate the closest colors where unlike flowers touch.
        static int[] SpiderPalette(BouquetFlowerProfile[] catalog, int[] cells, Random random)
        {
            int count=0; foreach(int type in cells)count=Math.Max(count,type);
            var order=new List<int>();for(int i=0;i<catalog.Length;i++)order.Add(i+1);Shuffle(order,random);
            var families=new Dictionary<string,List<int>>();
            foreach(int id in order){string color=BouquetThemes.ColorOf(catalog[id-1]);if(!families.ContainsKey(color))families[color]=new List<int>();families[color].Add(id);}
            // Keep white rare on pale tiles, but allow it when needed for distinct identities.
            if(families.Count>count && families.ContainsKey("white") && random.NextDouble()>=.15)families.Remove("white");
            var names=new List<string>(families.Keys);Shuffle(names,random);
            if(names.Count<count)return Palette(catalog,random,true); // Best effort for limited catalogs, never merge identities.
            var chosen=new List<string>();List<string> best=null;double bestMin=-1,bestSum=-1;
            Action<int> subset=null;subset=start=>{
                if(chosen.Count==count){double min=double.MaxValue,sum=0;for(int a=0;a<count;a++)for(int b=a+1;b<count;b++){double d=ColorDistance(chosen[a],chosen[b]);min=Math.Min(min,d);sum+=d;}if(min>bestMin+1e-9 || (Math.Abs(min-bestMin)<1e-9 && sum>bestSum+1e-9)){bestMin=min;bestSum=sum;best=new List<string>(chosen);}return;}
                for(int i=start;i<=names.Count-(count-chosen.Count);i++){chosen.Add(names[i]);subset(i+1);chosen.RemoveAt(chosen.Count-1);}
            };subset(0);
            var weights=new double[count,count];
            for(int i=0;i<25;i++)foreach(int j in new[]{i+1,i+5,i+4,i+6})
                if(j<25 && Math.Abs(i%5-j%5)<=1 && cells[i]>0 && cells[j]>0 && cells[i]!=cells[j]){int a=cells[i]-1,b=cells[j]-1;weights[a,b]+=j-i==1||j-i==5?2:1;weights[b,a]=weights[a,b];}
            // Dependencies are especially important: blockers should look unlike the cut.
            for(int a=0;a<25;a++)for(int b=a+1;b<25;b++)if(cells[a]==cells[b])
                foreach(int i in BouquetDrag.Path(a,b))if(cells[i]>0 && cells[i]!=cells[a]){int x=cells[a]-1,y=cells[i]-1;weights[x,y]+=3;weights[y,x]=weights[x,y];}
            var assignment=new int[count];var used=new bool[count];int[] winner=null;double bestScore=double.MinValue;
            Action<int> assign=null;assign=at=>{
                if(at==count){double score=0;for(int a=0;a<count;a++)for(int b=a+1;b<count;b++)score+=weights[a,b]*ColorDistance(best[assignment[a]],best[assignment[b]]);if(score>bestScore+1e-9){bestScore=score;winner=(int[])assignment.Clone();}return;}
                for(int i=0;i<count;i++)if(!used[i]){used[i]=true;assignment[at]=i;assign(at+1);used[i]=false;}
            };assign(0);
            var result=new List<int>();for(int i=0;i<count;i++)result.Add(families[best[winner[i]]][0]);foreach(int id in order)if(!result.Contains(id))result.Add(id);return result.ToArray();
        }
        static double ColorDistance(string a,string b){
            if(a==b)return 0;
            var x=RepresentativeColor(a);var y=RepresentativeColor(b);
            // OKLab measures lightness and opponent-color separation more usefully than raw RGB.
            var u=Lab(x);var v=Lab(y);double l=u[0]-v[0],a1=u[1]-v[1],b1=u[2]-v[2];
            return l*l+a1*a1+b1*b1;
        }
        static double[] Lab(int[] rgb){
            var c=new double[3];for(int i=0;i<3;i++){double value=rgb[i]/255.0;c[i]=value<=.04045?value/12.92:Math.Pow((value+.055)/1.055,2.4);}
            double l=Math.Pow(.4122214708*c[0]+.5363325363*c[1]+.0514459929*c[2],1.0/3),m=Math.Pow(.2119034982*c[0]+.6806995451*c[1]+.1073969566*c[2],1.0/3),s1=Math.Pow(.0883024619*c[0]+.2817188376*c[1]+.6299787005*c[2],1.0/3);
            return new[]{.2104542553*l+.793617785*m-.0040720468*s1,1.9779984951*l-2.428592205*m+.4505937099*s1,.0259040371*l+.7827717662*m-.808675766*s1};
        }
        static int[] RepresentativeColor(string color){
            switch(color){
                case "red":return new[]{220,40,50};
                case "pink":return new[]{245,125,185};
                case "orange":return new[]{245,130,25};
                case "yellow":return new[]{245,210,35};
                case "green":return new[]{90,170,70};
                case "blue":return new[]{65,125,240};
                case "purple":return new[]{145,65,205};
                case "white":return new[]{245,240,225};
                default:return new[]{128,128,128};
            }
        }
        internal static int ChooseType(Random random, int availableTypes, int differentFrom = 0)
        {
            if (availableTypes < 1 || (differentFrom > 0 && availableTypes < 2))
                throw new ArgumentException("A blocking dependency requires at least two flower types.");
            // Choose a whole group's type, without per-type quotas or a target variety count.
            int type = random.Next(1, availableTypes + (differentFrom == 0 ? 1 : 0));
            return differentFrom > 0 && type >= differentFrom ? type + 1 : type;
        }
        internal static void Shuffle<T>(List<T> items, Random random)
        {
            for (int i = items.Count - 1; i > 0; i--) { int j = random.Next(i + 1); T item = items[i]; items[i] = items[j]; items[j] = item; }
        }
        static void Transform(BouquetLevel board, int symmetry)
        {
            Func<int, int> map = i => {
                int x = i % 5, y = i / 5;
                if (symmetry >= 4) x = 4 - x;
                for (int n = 0; n < symmetry % 4; n++) { int old = x; x = 4 - y; y = old; }
                return y * 5 + x;
            };
            var cells = new int[25];
            for (int i = 0; i < 25; i++) cells[map(i)] = board.Cells[i];
            board.Cells = cells;
            foreach (var cut in board.Solution) { cut.Start = map(cut.Start); cut.End = map(cut.End); }
        }
        // Count complete ordered cut sequences, capped at two. Opposite drag directions
        // and endpoints that remove the same flowers are the same move. -1 means unknown.
        public static int CountSolutions(int[] cells, int nodeLimit = 50000,
            CancellationToken cancellation = default(CancellationToken))
        {
            if (cells == null || cells.Length != 25) throw new ArgumentException("Solution counting requires a 5x5 board.", nameof(cells));
            var search = new ExperimentBoardSearch(cells, Math.Max(1, nodeLimit), cancellation);
            try { return search.CountSolutions(search.Initial); }
            catch (ExperimentSearchLimitException) { return -1; }
        }
        // Uniqueness up to independent cut order. Find one winning partition, then
        // prove that no successful route contains a different flower-removal set.
        public static int CountSolutionCutSets(int[] cells, int nodeLimit = 50000,
            CancellationToken cancellation = default(CancellationToken))
        {
            if (cells == null || cells.Length != 25) throw new ArgumentException("Solution counting requires a 5x5 board.", nameof(cells));
            var search = new ExperimentBoardSearch(cells, Math.Max(1,nodeLimit), cancellation);
            try
            {
                var solution=search.Solution(); if(solution==null)return 0;
                var expected=new HashSet<uint>();var state=(int[])cells.Clone();
                foreach(var cut in solution)
                {
                    uint mask=0;foreach(int i in BouquetPuzzle.Selection(state,cut.Start,cut.End)){mask|=1u<<i;state[i]=0;}
                    expected.Add(mask);
                }
                return search.HasAlternativeCutSet(search.Initial,expected)?2:1;
            }
            catch(ExperimentSearchLimitException){return -1;}
        }
        public static BouquetBoardMetrics Analyze(BouquetLevel board, int nodeLimit = 50000,
            CancellationToken cancellation = default(CancellationToken))
        {
            var solver = new ExperimentBoardSearch(board.Cells, nodeLimit, cancellation);
            var metrics = new BouquetBoardMetrics();
            try
            {
                foreach (var move in solver.Moves(solver.Initial))
                {
                    metrics.OpeningCuts++;
                    if (solver.Solve(solver.Initial & ~move.Mask)) metrics.SafeOpeningCuts++;
                    else if (!solver.HasSingleton(solver.Initial & ~move.Mask)) metrics.DeferredTraps++;
                }
            }
            catch (ExperimentSearchLimitException) { return null; } // Unknown is not a proven trap.
            var state = (int[])board.Cells.Clone();
            foreach (var cut in board.Solution)
            {
                if (BouquetPuzzle.Selection(board.Cells, cut.Start, cut.End).Count == 0) metrics.BlockedGroups++;
                var selection = BouquetPuzzle.Selection(state, cut.Start, cut.End);
                if (BouquetDrag.Path(cut.Start, cut.End).Count > selection.Count) metrics.GapCuts++;
                foreach (int cell in selection) state[cell] = 0;
            }
            return metrics;
        }
    }

    // Pure bounded solver shared by candidate validation and difficulty measurement.
}

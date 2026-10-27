using System.Collections.Generic;

namespace Bomome.Bouquet.Domain
{
    // Mirror matching pairs; odd counts occupy the center of separate rows.
    public static class BouquetArrangement
    {
        public static int[] AssignToRows(int[] totals,int[] rows,int[] preferredOrder=null)
        {
            ValidateTotals(totals);
            if (rows == null) throw new System.ArgumentNullException(nameof(rows));
            foreach (int count in rows) if (count < 1 || count > 49) throw new System.ArgumentOutOfRangeException(nameof(rows));
            int total=0,rowTotal=0;foreach(int n in totals)total+=n;foreach(int n in rows)rowTotal+=n;
            if(total!=rowTotal)throw new System.ArgumentException("Layout and flower totals differ.");
            var order=new List<int>();
            if(preferredOrder!=null)foreach(int t in preferredOrder)if(t>0&&t<totals.Length&&totals[t]>0&&!order.Contains(t))order.Add(t);
            for(int t=1;t<totals.Length;t++)if(totals[t]>0&&!order.Contains(t))order.Add(t);
            var remaining=(int[])totals.Clone();var result=new int[total];var centers=new List<int>();int start=0;
            foreach(int n in rows){if(n%2==1)centers.Add(start+n/2);start+=n;}
            int center=0;bool mirror=true;
            foreach(int t in order)if(remaining[t]%2==1)
            {if(center==centers.Count){mirror=false;break;}result[centers[center++]]=t;remaining[t]--;}
            while(mirror&&center<centers.Count)
            {
                int type=order.Find(t=>remaining[t]>=2);
                if(type==0||center+1>=centers.Count){mirror=false;break;}
                result[centers[center++]]=type;result[centers[center++]]=type;remaining[type]-=2;
            }
            if(mirror)
            {
                start=0;
                foreach(int n in rows)
                {for(int c=0;c<n/2;c++){int type=0;foreach(int t in order)if(remaining[t]>=2&&(type==0||remaining[t]>remaining[type]))type=t;
                 if(type==0)throw new System.InvalidOperationException("Missing mirror pair.");
                 result[start+c]=result[start+n-1-c]=type;remaining[type]-=2;}start+=n;}
                return result;
            }
            // Alternating fallback consumes the original counts exactly.
            remaining=(int[])totals.Clone();int next=0;
            for(int i=0;i<total;i++)
            {while(remaining[order[next]]==0)next=(next+1)%order.Count;int type=order[next];result[i]=type;remaining[type]--;next=(next+1)%order.Count;}
            return result;
        }
        public static List<int[]> Split(int[] totals, int capacity)
        {
            ValidateTotals(totals);
            capacity = System.Math.Max(1, capacity);
            var types = new List<int>(); int normalTotal = 0, oversized = 0;
            for (int type = 1; type < totals.Length; type++)
            {
                if (totals[type] < 0) throw new System.ArgumentException("Flower counts cannot be negative.");
                if (totals[type] == 0) continue;
                types.Add(type);
                if (totals[type] > capacity) oversized++; else normalTotal += totals[type];
            }
            if (types.Count == 0) return new List<int[]> { new int[totals.Length] };
            types.Sort((a, b) => totals[a] == totals[b] ? a.CompareTo(b) : totals[b].CompareTo(totals[a]));
            int minimum = oversized + (normalTotal + capacity - 1) / capacity;
            int budget = 50000;
            for (int groups = System.Math.Max(1, minimum); groups <= types.Count && budget > 0; groups++)
            {
                var search = new WholeTypeSplit(totals, types, capacity, groups);
                search.Find(0, 0, ref budget);
                if (search.Best == null) continue;
                var result = new List<int[]>();
                for (int group = 0; group < groups; group++) result.Add(new int[totals.Length]);
                for (int i = 0; i < types.Count; i++) result[search.Best[i]][types[i]] = totals[types[i]];
                return result;
            }
            // A bounded layout search can use a certified count-preserving greedy arrangement.
            var fallback = new List<int[]>(); var loads = new List<int>();
            foreach (int type in types)
            {
                int target = -1;
                for (int i = 0; i < loads.Count; i++)
                    if (totals[type] <= capacity && loads[i] + totals[type] <= capacity && (target < 0 || loads[i] > loads[target])) target = i;
                if (target < 0) { target = fallback.Count; fallback.Add(new int[totals.Length]); loads.Add(0); }
                fallback[target][type] = totals[type]; loads[target] += totals[type];
            }
            return fallback;
        }

        // Exact balanced partitioning: the game's catalog contributes at most eight types per board.
        sealed class WholeTypeSplit
        {
            readonly int[] totals, loads, assignment;
            readonly List<int> types;
            readonly int capacity;
            int bestRange = int.MaxValue;
            long bestSquares = long.MaxValue;
            public int[] Best;
            public WholeTypeSplit(int[] totals, List<int> types, int capacity, int groups)
            {
                this.totals = totals; this.types = types; this.capacity = capacity;
                loads = new int[groups]; assignment = new int[types.Count];
            }
            public void Find(int index, int used, ref int budget)
            {
                if (--budget < 0 || types.Count - index < loads.Length - used) return;
                if (index == types.Count)
                {
                    if (used != loads.Length) return;
                    int min = int.MaxValue, max = 0; long squares = 0;
                    foreach (int load in loads) { min = System.Math.Min(min, load); max = System.Math.Max(max, load); squares += (long)load * load; }
                    int range = max - min;
                    if (range < bestRange || (range == bestRange && squares < bestSquares))
                    { bestRange = range; bestSquares = squares; Best = (int[])assignment.Clone(); }
                    return;
                }
                int count = totals[types[index]];
                var triedLoads = new HashSet<int>();
                for (int group = 0; group < System.Math.Min(used + 1, loads.Length); group++)
                {
                    int load = loads[group];
                    if (!triedLoads.Add(load)) continue;
                    // An oversized type owns a bouquet; it never shares or splits.
                    if (load > 0 && (count > capacity || load + count > capacity)) continue;
                    assignment[index] = group; loads[group] += count;
                    Find(index + 1, used + (group == used ? 1 : 0), ref budget);
                    loads[group] -= count;
                }
            }
        }
        private static void ValidateTotals(int[] totals)
        {
            if (totals == null) throw new System.ArgumentNullException(nameof(totals));
            if (totals.Length < 2 || totals[0] != 0) throw new System.ArgumentException("Flower totals require an empty zero index.");
            long count = 0;
            foreach (int total in totals)
            {
                if (total < 0) throw new System.ArgumentException("Flower totals cannot be negative.");
                count += total;
            }
            if (count > BoardGeometry.MaximumSize * BoardGeometry.MaximumSize) throw new System.ArgumentException("Layout exceeds the supported board capacity.");
        }
        public static List<List<int>> Build(int[] totals, int maximumColumns)
        {
            ValidateTotals(totals);
            if (maximumColumns < 2 || maximumColumns > 13) throw new System.ArgumentOutOfRangeException(nameof(maximumColumns));
            int columns = maximumColumns;
            int total = 0, odd = 0;
            for (int type = 1; type < totals.Length; type++)
            { total += totals[type]; odd += totals[type] % 2; }
            var rows = new List<List<int>>();
            if (total == 0) return rows;
            int count = System.Math.Max(odd, (total + columns - 1) / columns);
            // An odd-length row cannot use the last cell of an even capacity.
            while (count * (columns - columns % 2) - (columns % 2 == 0 ? odd : -odd) < total) count++;
            for (int i = 0; i < count; i++) rows.Add(new List<int>());
            int center = 0;
            var remaining = (int[])totals.Clone();
            for (int type = 1; type < remaining.Length; type++)
                if (remaining[type] % 2 != 0) { rows[center++].Add(type); remaining[type]--; }
            while (true)
            {
                int type = 0;
                for (int t = 1; t < remaining.Length; t++)
                    if (remaining[t] > 0 && (type == 0 || remaining[t] > remaining[type])) type = t;
                if (type == 0) break;
                int target = -1;
                for (int row = 0; row < rows.Count; row++)
                    if (rows[row].Count + 2 <= columns && (target < 0 || rows[row].Count + row * .4f < rows[target].Count + target * .4f)) target = row;
                rows[target].Insert(0, type); rows[target].Add(type); remaining[type] -= 2;
            }
            rows.RemoveAll(row => row.Count == 0);
            // Broad rows at the back, narrower rows towards the ribbon.
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i]; int j = i;
                while (j > 0 && rows[j - 1].Count < row.Count) { rows[j] = rows[j - 1]; j--; }
                rows[j] = row;
            }
            return rows;
        }
    }
}

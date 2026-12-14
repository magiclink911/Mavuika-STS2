using MavuikaSim.Core.Rng;

namespace MavuikaSim.Core.World;

public enum Room { Monster, Unknown, Elite, Rest, Shop, Chest, Ancient, Boss, Event }

public sealed class Point(int row, int col)
{
    public int Row { get; } = row;
    public int Col { get; } = col;
    public Room Type { get; internal set; }
    internal readonly List<Point> Next = [], Prev = [];
    public IReadOnlyList<Point> Children => Next.AsReadOnly();
    internal void Connect(Point other)
    {
        if (Next.Contains(other)) return;
        Next.Add(other);
        other.Prev.Add(this);
    }
}

// Immutable after generation. Run branches can safely share the graph.
public sealed class ActMap
{
    public int Act { get; }
    public int Floors => 18 - Act;
    public Point Start { get; } = new(0, 3) { Type = Room.Ancient };
    public Point Boss { get; }
    public IReadOnlyList<Point> Points { get; }
    public int TreasureRow => Floors - 8;

    public ActMap(int act, ulong seed)
    {
        if (act is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(act));
        Act = act;
        Boss = new(Floors-1, 3) { Type = Room.Boss };
        var rng = new Xoshiro256StarStar(Xoshiro256StarStar.Derive(seed, $"act_{act}_map"));
        int Gaussian(int mean, int lo, int hi)
        {
            int v;
            do v = (int)Math.Round(mean + Math.Sqrt(-2*Math.Log(1-rng.NextDouble())) *
                Math.Sin(2*Math.PI*(1-rng.NextDouble())));
            while (v < lo || v > hi);
            return v;
        }
        int rests = act == 3 ? 5+rng.NextInt(2) : Gaussian(8-act, 6, 7);
        int unknowns = Gaussian(12, 10, 14) - (act == 1 ? 0 : 1);
        int last = Floors-2;
        var grid = new Point?[Floors,7];
        Point Node(int row, int col) => grid[row,col] ??= new(row,col);
        int[] offsets = [-1, 0, 1];
        for (int path = 0; path < 7; path++)
        {
            int col;
            do col = rng.NextInt(7); while (path == 1 && col == Start.Next[0].Col);
            var current = Node(1, col);
            Start.Connect(current);
            for (int row = 1; row < last; row++)
            {
                rng.Shuffle(offsets);
                foreach (int step in offsets)
                {
                    int dest = Math.Clamp(col+step, 0, 6);
                    if (dest != col && grid[row,dest]?.Next.Any(n => n.Col == col) == true) continue;
                    var next = Node(row+1, dest);
                    current.Connect(next);
                    current = next;
                    col = dest;
                    break;
                }
            }
            current.Connect(Boss);
        }
        var all = grid.OfType<Point>().ToList();
        foreach (var p in all)
        {
            if (p.Row == last) p.Type = Room.Rest;
            if (p.Row == TreasureRow) p.Type = Room.Chest;
        }
        bool Free(Point p) => p.Row > 1 && p.Row < last && p.Row != TreasureRow && p.Type == Room.Monster;
        bool Valid(Point p, Room type)
        {
            if (p.Row < 6 && type is Room.Elite or Room.Rest || p.Row >= last-2 && type == Room.Rest) return false;
            if (type != Room.Unknown && (p.Next.Any(n => n.Type == type) || p.Prev.Any(n => n.Type == type))) return false;
            return !p.Prev.Any(parent => parent.Next.Any(n => n != p && n.Type == type));
        }
        var queue = new Queue<Room>();
        void Fill(Room type, int n) { for (int i = 0; i < n; i++) queue.Enqueue(type); }
        Fill(Room.Rest, rests); Fill(Room.Shop, 3); Fill(Room.Elite, 5); Fill(Room.Unknown, unknowns);
        var open = all.FindAll(Free);
        rng.Shuffle(open);
        foreach (var p in open)
            for (int k = queue.Count; k > 0; k--)
            {
                var type = queue.Dequeue();
                if (Valid(p, type)) { p.Type = type; break; }
                queue.Enqueue(type);
            }

        for (int pass = 0; pass < 3; pass++)
        {
            Prune(Start, all, rng);
            bool repaired = false;
            foreach (var (type, target) in new[] { (Room.Shop,3), (Room.Elite,5), (Room.Rest,rests), (Room.Unknown,unknowns) })
            {
                int needed = target - all.Count(p => p.Type == type);
                if (needed <= 0) continue;
                var candidates = all.FindAll(Free);
                rng.Shuffle(candidates);
                foreach (var p in candidates)
                    if (Valid(p, type))
                    {
                        p.Type = type;
                        repaired = true;
                        if (--needed == 0) break;
                    }
            }
            if (!repaired) break;
        }
        Points = Array.AsReadOnly<Point>([Start, .. all, Boss]);
    }

    // Collapse redundant corridors between a fork and its merge. Never remove a shared node.
    static void Prune(Point start, List<Point> all, Xoshiro256StarStar rng)
    {
        foreach (var parent in all.Prepend(start).Reverse().ToArray())
        {
            if (parent.Next.Count <= 1) continue;
            var paths = new HashSet<(Point, string)>();
            var children = parent.Next.ToList();
            rng.Shuffle(children);
            foreach (var child in children)
            {
                if (parent == start && parent.Next.Count <= 2) break;
                var chain = new List<Point>();
                var n = child;
                while (n.Prev.Count == 1 && n.Next.Count == 1)
                {
                    chain.Add(n);
                    n = n.Next[0];
                }
                if (chain.Count == 0 || paths.Add((n, string.Join(',', chain.Select(p => p.Type))))) continue;
                parent.Next.Remove(child);
                n.Prev.Remove(chain[^1]);
                foreach (var p in chain) all.Remove(p);
            }
        }
    }
}

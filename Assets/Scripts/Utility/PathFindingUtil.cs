using UnityEngine;
using System.Collections.Generic;

public static class PathFindingUtil
{
    public enum Bias { XBias, YBias }

    public static bool CheckMovable(Node[,] grid, Node start, Node end)
    {
        if (grid == null || start == null || end == null) return false;
        if (!start.walkable || !end.walkable) return false;
        if (end.occupied) return false;
        if (start == end) return true;

        // Simple BFS from end to mark reachable free cells
        int w = grid.GetLength(0), h = grid.GetLength(1);
        bool[,] visited = new bool[w, h];
        Queue<Node> q = new Queue<Node>();

        visited[end.x, end.y] = true;
        q.Enqueue(end);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == start && !start.occupied) return true;

            TryEnqueue(cur.x + 1, cur.y);
            TryEnqueue(cur.x - 1, cur.y);
            TryEnqueue(cur.x, cur.y + 1);
            TryEnqueue(cur.x, cur.y - 1);

            void TryEnqueue(int x, int y)
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return;
                var n = grid[x, y];
                if (!n.walkable || n.occupied || visited[x, y]) return;
                visited[x, y] = true;
                q.Enqueue(n);
            }
        }

        if (!start.occupied) return false;

        // If start is occupied, any free neighbor that is reachable is acceptable
        return IsFreeReachable(start.x + 1, start.y) ||
               IsFreeReachable(start.x - 1, start.y) ||
               IsFreeReachable(start.x, start.y + 1) ||
               IsFreeReachable(start.x, start.y - 1);

        bool IsFreeReachable(int x, int y)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            var n = grid[x, y];
            return n.walkable && !n.occupied && visited[x, y];
        }
    }

    public static List<Node> FindNodePath(Node[,] grid, Node start, Node end, Bias bias)
    {
        if (grid == null || start == null || end == null) return null;
        if (!start.walkable || !end.walkable || end.occupied) return null;

        int w = grid.GetLength(0), h = grid.GetLength(1);
        bool[,] closed = new bool[w, h];
        Node[,] cameFrom = new Node[w, h];
        int[,] gCost = new int[w, h];

        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                gCost[x, y] = int.MaxValue;

        gCost[start.x, start.y] = 0;

        var open = new List<Node>(w * h) { start };

        while (open.Count > 0)
        {
            Node current = PopLowestF(open, gCost, end);
            if (current == end)
                return ReconstructPath(cameFrom, start, end);

            closed[current.x, current.y] = true;

            foreach (var n in Neighbors(grid, current, bias))
            {
                if (!n.walkable) continue;
                if (n.occupied && n != start) continue;
                if (closed[n.x, n.y]) continue;

                int tentative = gCost[current.x, current.y] + Manhattan(current, n);
                if (tentative < gCost[n.x, n.y])
                {
                    gCost[n.x, n.y] = tentative;
                    cameFrom[n.x, n.y] = current;
                    if (!open.Contains(n)) open.Add(n);
                }
            }
        }

        return null;
    }

    public static Vector3[] FindVectorPath(Node[,] grid, Node start, Node end, Bias bias = Bias.XBias)
    {
        var nodes = FindNodePath(grid, start, end, bias);
        if (nodes == null) return null;
        var pts = new List<Vector3>(nodes.Count);
        for (int i = 0; i < nodes.Count; i++) pts.Add(nodes[i].position);
        return SimplifyColinear(pts).ToArray();
    }

    public static Node FindClosestNode(Node[,] grid, Vector3 position)
    {
        if (grid == null) return null;
        int w = grid.GetLength(0), h = grid.GetLength(1);
        Node best = null;
        float bestSq = float.MaxValue;
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                var n = grid[x, y];
                float d = (position - n.position).sqrMagnitude;
                if (d < bestSq)
                {
                    bestSq = d;
                    best = n;
                }
            }
        return best;
    }

    static IEnumerable<Node> Neighbors(Node[,] grid, Node n, Bias bias)
    {
        int w = grid.GetLength(0), h = grid.GetLength(1);
        int x = n.x, y = n.y;

        if (bias == Bias.XBias)
        {
            if (x - 1 >= 0) yield return grid[x - 1, y];
            if (x + 1 < w) yield return grid[x + 1, y];
            if (y + 1 < h) yield return grid[x, y + 1];
            if (y - 1 >= 0) yield return grid[x, y - 1];
        }
        else
        {
            if (y + 1 < h) yield return grid[x, y + 1];
            if (y - 1 >= 0) yield return grid[x, y - 1];
            if (x - 1 >= 0) yield return grid[x - 1, y];
            if (x + 1 < w) yield return grid[x + 1, y];
        }
    }

    static Node PopLowestF(List<Node> open, int[,] gCost, Node goal)
    {
        int bestI = 0;
        Node best = open[0];
        int bestF = gCost[best.x, best.y] + Manhattan(best, goal);
        int bestH = Manhattan(best, goal);

        for (int i = 1; i < open.Count; i++)
        {
            var c = open[i];
            int g = gCost[c.x, c.y];
            int h = Manhattan(c, goal);
            int f = g + h;
            if (f < bestF || (f == bestF && h < bestH))
            {
                best = c; bestI = i; bestF = f; bestH = h;
            }
        }
        open[bestI] = open[^1];
        open.RemoveAt(open.Count - 1);
        return best;
    }

    static List<Node> ReconstructPath(Node[,] cameFrom, Node start, Node end)
    {
        var path = new List<Node>();
        var cur = end;
        while (cur != null && cur != start)
        {
            path.Add(cur);
            cur = cameFrom[cur.x, cur.y];
        }
        if (cur == start) path.Add(start);
        path.Reverse();
        return path;
    }

    static int Manhattan(Node a, Node b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

    static List<Vector3> SimplifyColinear(List<Vector3> pts)
    {
        if (pts == null || pts.Count < 3) return pts ?? new List<Vector3>();
        var outPts = new List<Vector3>(pts.Count) { pts[0] };
        for (int i = 1; i < pts.Count - 1; i++)
        {
            Vector3 a = pts[i - 1];
            Vector3 b = pts[i];
            Vector3 c = pts[i + 1];
            var d1 = (b - a).normalized;
            var d2 = (c - b).normalized;
            if (!NearlyEqual(d1, d2)) outPts.Add(b);
        }
        outPts.Add(pts[^1]);
        return outPts;

        bool NearlyEqual(Vector3 u, Vector3 v) => Vector3.SqrMagnitude(u - v) < 1e-6f;
    }
}

public class Node
{
    public int index;
    public Vector3 position;
    public bool walkable = false;
    public bool occupied = false;
    public int x, y;

    public Node(int _x, int _y)
    {
        x = _x;
        y = _y;
    }
}

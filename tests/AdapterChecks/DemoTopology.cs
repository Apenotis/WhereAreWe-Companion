// Orthogonal reachability for the authored demo regression checks.
internal static class DemoTopology
{
    internal static HashSet<int> Reachable(IReadOnlySet<int> tiles, int width, int start, Func<int,int,bool> passable)
    {
        if (width <= 0 || start < 0 || !tiles.Contains(start))
            return [];

        var reachable = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.TryDequeue(out int current))
        {
            for (int side = 0; side < 4; side++)
            {
                int neighbor = Neighbor(current, width, side);
                if (neighbor >= 0 && tiles.Contains(neighbor) && !reachable.Contains(neighbor) &&
                    passable(current, side) && reachable.Add(neighbor))
                    queue.Enqueue(neighbor);
            }
        }
        return reachable;
    }

    internal static int Neighbor(int cell, int width, int side)
    {
        int col = cell % width;
        return side switch
        {
            0 when cell >= width => cell - width,
            1 when col + 1 < width && cell < int.MaxValue => cell + 1,
            2 when cell <= int.MaxValue - width => cell + width,
            3 when col > 0 => cell - 1,
            _ => -1
        };
    }
}

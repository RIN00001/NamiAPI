using System.Collections.Generic;
using UnityEngine;

/// <summary>Grid A* navigation over the room's non-trigger furniture and wall colliders.</summary>
public sealed class RoomPathfinder : MonoBehaviour
{
    // Grid bounds follow the walkable edge of the expanded painting.
    const float MinX = -NamiOffice.HalfWidth + 1.5f;
    const float MaxX = NamiOffice.HalfWidth - .5f;
    const float MinY = -NamiOffice.HalfHeight + .5f;
    const float MaxY = NamiOffice.HalfHeight - 1.5f;
    const float CellSize = .125f;
    const int NeighborCount = 8;

    static readonly Vector2Int[] Neighbors =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1),
        new Vector2Int(1, 1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    public Vector3[] FindPath(Vector3 start, Vector3 destination, float radius, Transform mover)
    {
        if (IsClear(destination, radius, mover) && HasLineOfSight(start, destination, radius, mover))
            return new[] { destination };
        int width = Mathf.RoundToInt((MaxX - MinX) / CellSize) + 1;
        int height = Mathf.RoundToInt((MaxY - MinY) / CellSize) + 1;
        var startCell = ToCell(start, width, height);
        var goalCell = ToCell(destination, width, height);
        var walkable = new sbyte[width, height];
        var costs = new float[width, height];
        var parents = new Vector2Int[width, height];
        var closed = new bool[width, height];

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                costs[x, y] = float.PositiveInfinity;

        // The mover can be touching a collider as it asks for a route; let it leave its current cell.
        walkable[startCell.x, startCell.y] = 1;
        if (!IsWalkable(goalCell, width, height, radius, mover, walkable))
        {
            if (!TryFindNearbyGoal(goalCell, width, height, radius, mover, walkable, out goalCell))
                return null;
        }

        var open = new MinHeap();
        costs[startCell.x, startCell.y] = 0f;
        open.Push(Flatten(startCell, height), Heuristic(startCell, goalCell));

        bool found = false;
        while (open.Count > 0)
        {
            int currentIndex = open.Pop();
            Vector2Int current = Unflatten(currentIndex, height);
            if (closed[current.x, current.y]) continue;
            if (current == goalCell) { found = true; break; }
            closed[current.x, current.y] = true;

            for (int i = 0; i < NeighborCount; i++)
            {
                Vector2Int offset = Neighbors[i];
                Vector2Int next = current + offset;
                if (!IsWalkable(next, width, height, radius, mover, walkable) || closed[next.x, next.y]) continue;
                if (offset.x != 0 && offset.y != 0 &&
                    (!IsWalkable(current + new Vector2Int(offset.x, 0), width, height, radius, mover, walkable) ||
                     !IsWalkable(current + new Vector2Int(0, offset.y), width, height, radius, mover, walkable)))
                    continue;

                float nextCost = costs[current.x, current.y] + (offset.x != 0 && offset.y != 0 ? 1.41421356f : 1f);
                if (nextCost >= costs[next.x, next.y]) continue;
                costs[next.x, next.y] = nextCost;
                parents[next.x, next.y] = current;
                open.Push(Flatten(next, height), nextCost + Heuristic(next, goalCell));
            }
        }

        if (!found) return null;
        var reversed = new List<Vector3>();
        Vector2Int cursor = goalCell;
        while (cursor != startCell)
        {
            reversed.Add(ToWorld(cursor));
            cursor = parents[cursor.x, cursor.y];
        }
        reversed.Reverse();

        // Keep the authored endpoint when it is clear; otherwise end at the closest safe grid cell.
        if (IsClear(destination, radius, mover) &&
            (reversed.Count == 0 || Vector2.Distance(reversed[reversed.Count - 1], destination) > .04f))
            reversed.Add(destination);
        if (reversed.Count == 0) reversed.Add(ToWorld(goalCell));
        return Smooth(start, reversed, radius, mover);
    }

    /// <summary>
    /// String-pulls the grid route: from each corner, skip ahead to the farthest point that can be
    /// reached in a straight line without touching furniture. Removes the zig-zag "extra steps" of
    /// an 8-direction grid so characters walk direct, natural lines.
    /// </summary>
    static Vector3[] Smooth(Vector3 start, List<Vector3> points, float radius, Transform mover)
    {
        var result = new List<Vector3>(points.Count);
        Vector3 anchor = start;
        int index = 0;
        while (index < points.Count)
        {
            int farthest = index;
            for (int candidate = points.Count - 1; candidate > index; candidate--)
            {
                if (HasLineOfSight(anchor, points[candidate], radius, mover)) { farthest = candidate; break; }
            }
            result.Add(points[farthest]);
            anchor = points[farthest];
            index = farthest + 1;
        }
        return result.ToArray();
    }

    public static bool HasLineOfSight(Vector2 from, Vector2 to, float radius, Transform mover)
    {
        Vector2 direction = to - from;
        float distance = direction.magnitude;
        if (distance < .001f) return true;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(from, radius, direction / distance, distance, Physics2D.AllLayers);
        foreach (RaycastHit2D hit in hits)
        {
            Collider2D obstacle = hit.collider;
            if (obstacle == null || obstacle.isTrigger) continue;
            Transform owner = obstacle.transform;
            if (mover != null && (owner == mover || owner.IsChildOf(mover) || mover.IsChildOf(owner))) continue;
            if (obstacle.GetComponentInParent<PlayerMovement>() != null ||
                obstacle.GetComponentInParent<CustomerController>() != null) continue;
            // Starting while grazing a wall is fine; only obstacles ahead of the mover block the line.
            if (hit.distance <= .0001f && Vector2.Dot(hit.normal, direction) >= 0f) continue;
            return false;
        }
        return true;
    }

    /// <summary>Shortest route to whichever of the candidate destinations is cheapest to reach.</summary>
    public Vector3[] FindBestPath(Vector3 start, Vector3[] candidates, float radius, Transform mover)
    {
        Vector3[] best = null;
        float bestLength = float.PositiveInfinity;
        if (candidates == null) return null;
        foreach (Vector3 candidate in candidates)
        {
            Vector3[] path = FindPath(start, candidate, radius, mover);
            if (path == null) continue;
            float length = PathLength(start, path);
            if (length < bestLength) { bestLength = length; best = path; }
        }
        return best;
    }

    public static float PathLength(Vector3 start, Vector3[] path)
    {
        if (path == null) return float.PositiveInfinity;
        float length = 0f;
        Vector3 previous = start;
        foreach (Vector3 point in path) { length += Vector2.Distance(previous, point); previous = point; }
        return length;
    }

    public Vector3[] FindPathThrough(Vector3 start, Vector3 destination, float radius, Transform mover,
        params Vector3[] waypoints)
    {
        var combined = new List<Vector3>();
        Vector3 segmentStart = start;
        int waypointCount = waypoints != null ? waypoints.Length : 0;
        for (int i = 0; i <= waypointCount; i++)
        {
            Vector3 segmentEnd = i < waypointCount ? waypoints[i] : destination;
            Vector3[] segment = FindPath(segmentStart, segmentEnd, radius, mover);
            if (segment == null) return null;
            foreach (Vector3 point in segment)
            {
                if (combined.Count == 0 || (combined[combined.Count - 1] - point).sqrMagnitude > .001f)
                    combined.Add(point);
            }
            segmentStart = segmentEnd;
        }
        return combined.ToArray();
    }

    bool TryFindNearbyGoal(Vector2Int origin, int width, int height, float radius, Transform mover,
        sbyte[,] walkable, out Vector2Int result)
    {
        result = origin;
        int maxRadius = Mathf.CeilToInt(1.2f / CellSize);
        for (int ring = 1; ring <= maxRadius; ring++)
        {
            float bestDistance = float.PositiveInfinity;
            bool found = false;
            for (int dx = -ring; dx <= ring; dx++)
            {
                for (int dy = -ring; dy <= ring; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != ring) continue;
                    var candidate = origin + new Vector2Int(dx, dy);
                    if (!IsWalkable(candidate, width, height, radius, mover, walkable)) continue;
                    float distance = (ToWorld(candidate) - ToWorld(origin)).sqrMagnitude;
                    if (distance >= bestDistance) continue;
                    bestDistance = distance;
                    result = candidate;
                    found = true;
                }
            }
            if (found) return true;
        }
        return false;
    }

    bool IsWalkable(Vector2Int cell, int width, int height, float radius, Transform mover, sbyte[,] cache)
    {
        if (cell.x < 0 || cell.y < 0 || cell.x >= width || cell.y >= height) return false;
        if (cache[cell.x, cell.y] != 0) return cache[cell.x, cell.y] > 0;
        bool clear = IsClear(ToWorld(cell), radius, mover);
        cache[cell.x, cell.y] = clear ? (sbyte)1 : (sbyte)-1;
        return clear;
    }

    public static bool IsClear(Vector2 point, float radius, Transform mover)
    {
        Collider2D[] overlaps = Physics2D.OverlapCircleAll(point, radius, Physics2D.AllLayers);
        foreach (Collider2D obstacle in overlaps)
        {
            if (obstacle == null || obstacle.isTrigger) continue;
            Transform owner = obstacle.transform;
            if (mover != null && (owner == mover || owner.IsChildOf(mover) || mover.IsChildOf(owner))) continue;
            if (obstacle.GetComponentInParent<PlayerMovement>() != null ||
                obstacle.GetComponentInParent<CustomerController>() != null) continue;
            return false;
        }
        return true;
    }

    static Vector2Int ToCell(Vector3 point, int width, int height)
    {
        int x = Mathf.Clamp(Mathf.RoundToInt((point.x - MinX) / CellSize), 0, width - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt((point.y - MinY) / CellSize), 0, height - 1);
        return new Vector2Int(x, y);
    }

    static Vector3 ToWorld(Vector2Int cell) => new Vector3(MinX + cell.x * CellSize, MinY + cell.y * CellSize, 0f);
    static int Flatten(Vector2Int cell, int height) => cell.x * height + cell.y;
    static Vector2Int Unflatten(int index, int height) => new Vector2Int(index / height, index % height);

    static float Heuristic(Vector2Int from, Vector2Int to)
    {
        int dx = Mathf.Abs(from.x - to.x);
        int dy = Mathf.Abs(from.y - to.y);
        int diagonal = Mathf.Min(dx, dy);
        return diagonal * 1.41421356f + Mathf.Max(dx, dy) - diagonal;
    }

    sealed class MinHeap
    {
        struct Entry
        {
            public int index;
            public float priority;
            public Entry(int nodeIndex, float nodePriority) { index = nodeIndex; priority = nodePriority; }
        }

        readonly List<Entry> entries = new List<Entry>();
        public int Count => entries.Count;

        public void Push(int index, float priority)
        {
            entries.Add(new Entry(index, priority));
            int child = entries.Count - 1;
            while (child > 0)
            {
                int parent = (child - 1) / 2;
                if (entries[parent].priority <= entries[child].priority) break;
                Swap(parent, child);
                child = parent;
            }
        }

        public int Pop()
        {
            int result = entries[0].index;
            int last = entries.Count - 1;
            entries[0] = entries[last];
            entries.RemoveAt(last);
            int parent = 0;
            while (true)
            {
                int left = parent * 2 + 1;
                if (left >= entries.Count) break;
                int right = left + 1;
                int smallest = right < entries.Count && entries[right].priority < entries[left].priority ? right : left;
                if (entries[parent].priority <= entries[smallest].priority) break;
                Swap(parent, smallest);
                parent = smallest;
            }
            return result;
        }

        void Swap(int first, int second)
        {
            Entry value = entries[first];
            entries[first] = entries[second];
            entries[second] = value;
        }
    }
}

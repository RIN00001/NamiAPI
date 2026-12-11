using System.Collections.Generic;
using UnityEngine;

/// <summary>Grid A* navigation over the room's non-trigger furniture and wall colliders.</summary>
public sealed class RoomPathfinder : MonoBehaviour
{
    const float MinX = -3.8f;
    const float MaxX = 3.8f;
    const float MinY = -3.8f;
    const float MaxY = 3.2f;
    const float CellSize = .2f;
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
        if (reversed.Count == 0) reversed.Add(destination);
        return reversed.ToArray();
    }

    public static Vector3[] WorkstationRoute(Vector3 destination)
    {
        if (destination.x >= 0f || destination.y <= 0f) return null;
        return new[]
        {
            new Vector3(1f, 2.95f),
            new Vector3(.2f, 2.95f)
        };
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

    static bool IsClear(Vector2 point, float radius, Transform mover)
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

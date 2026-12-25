using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Сітка рівня: де стіни, де світло, і пошук найкоротшого шляху вулицями.</summary>
public class LevelGrid : MonoBehaviour
{
    [SerializeField] private Tilemap roads;
    [SerializeField] private Vector2Int size;
    [SerializeField] private StreetLamp[] lamps;

    private static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

    public Vector2Int Size => size;
    public IReadOnlyList<StreetLamp> Lamps => lamps;

    public Vector2Int ToCell(Vector2 point) => Vector2Int.FloorToInt(point);
    public Vector2 ToPoint(Vector2Int cell) => cell + new Vector2(0.5f, 0.5f);
    public bool IsRoad(Vector2Int cell) => roads.HasTile((Vector3Int)cell);

    public bool IsSafe(Vector2 point)
    {
        foreach (StreetLamp lamp in lamps)
            if (lamp.IsInSafeZone(point)) return true;
        return false;
    }

    public bool IsSafe(Vector2Int cell) => IsSafe(ToPoint(cell));

    public IEnumerable<Vector2Int> Neighbours(Vector2Int cell)
    {
        foreach (Vector2Int step in Steps)
            if (IsRoad(cell + step)) yield return cell + step;
    }

    /// <summary>
    /// Пошук у ширину. Повертає шлях від start (не входить у список) до найближчої клітинки,
    /// для якої isGoal дає true, або null, якщо дійти не можна.
    /// </summary>
    public List<Vector2Int> FindPath(Vector2Int start, Func<Vector2Int, bool> isGoal, Func<Vector2Int, bool> isAllowed)
    {
        var from = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            if (isGoal(cell))
            {
                var path = new List<Vector2Int>();
                for (; cell != start; cell = from[cell]) path.Add(cell);
                path.Reverse();
                return path;
            }
            foreach (Vector2Int next in Neighbours(cell))
            {
                if (from.ContainsKey(next) || !isAllowed(next)) continue;
                from[next] = cell;
                queue.Enqueue(next);
            }
        }
        return null;
    }
}

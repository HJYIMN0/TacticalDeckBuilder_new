using System.Collections.Generic;
using UnityEngine;

public class TileManager : GenericSingleton<TileManager>
{
    [SerializeField] float cellSize = 1f;

    [Header("Terreno")]
    [Tooltip("Dislivello massimo tra i bordi di due tile adiacenti per poter passare dall'una all'altra.")]
    [SerializeField, Min(0f)] float maxStepHeight = 0.5f;
    [Tooltip("Una tile più inclinata di così non è calpestabile.")]
    [SerializeField, Range(0f, 89f)] float maxWalkableSlope = 45f;

    public override bool IsDestroyedOnLoad() => true;
    public override bool ShouldDetatchFromParent() => true;

    readonly Dictionary<Vector2Int, Tile> tiles = new Dictionary<Vector2Int, Tile>();

    public Vector2Int WorldToCoord(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / cellSize),
            Mathf.RoundToInt(worldPos.z / cellSize));
    }

    public void Register(Tile tile)
    {
        Vector2Int coord = tile.Coord;

        if (tiles.TryGetValue(coord, out Tile existing) && existing != tile)
            Debug.LogWarning($"[TileManager] {tile.name} e {existing.name} stessa coord {coord}: sovrascrivo");

        tiles[coord] = tile;
    }

    public Tile GetTile(Vector2Int coord)
    {
        if (tiles.TryGetValue(coord, out Tile tile)) return tile;
        Debug.Log($"[TileManager] Nessuna tile in {coord}. Registrate: {string.Join(" ", tiles.Keys)}");
        return null;
    }

    public bool TryGetTile(Vector2Int coord, out Tile tile)
    {
        return tiles.TryGetValue(coord, out tile);
    }

    public int GetDistance(Tile a, Tile b)
    {
        return Mathf.Abs(a.Coord.x - b.Coord.x) + Mathf.Abs(a.Coord.y - b.Coord.y);
    }

    // BFS su 4 direzioni. Non richiede che start sia walkable (sopra c'è l'unità stessa).
    // Il goal è raggiungibile solo se è una tile walkable.
    // `mover`: se passato, ignora le tile occupate da alleati del mover (ma non il goal).
    public bool TryGetPath(Tile start, Tile goal, int maxDistance, out List<Tile> path,
    Unit mover = null, bool canPassThroughEnemies = false)
    {
        path = null;
        if (start == null || goal == null) return false;

        if (start == goal)
        {
            path = new List<Tile> { start };
            return true;
        }

        var queue = new Queue<Tile>();
        var cameFrom = new Dictionary<Tile, Tile>();
        var dist = new Dictionary<Tile, int>();

        queue.Enqueue(start);
        cameFrom[start] = null;
        dist[start] = 0;

        while (queue.Count > 0)
        {
            Tile current = queue.Dequeue();
            if (current == goal) break;

            foreach (Tile neighbor in GetNeighbors(current))
            {
                if (neighbor == null) continue;
                if (!neighbor.IsWalkable && neighbor != goal) continue;
                if (!CanStep(current, neighbor)) continue;
                if (cameFrom.ContainsKey(neighbor)) continue;

                // Goal occupato: mai valido (non può fermarsi su un'unità)
                if (neighbor == goal && neighbor.Occupant != null) continue;

                if (neighbor.Occupant != null)
                {
                    // Alleati bloccano sempre
                    if (mover != null && neighbor.Occupant.Faction == mover.Faction) continue;
                    // Nemici: bloccano solo se non si può attraversare
                    if (!canPassThroughEnemies) continue;
                }

                int nd = dist[current] + 1;
                if (nd > maxDistance) continue;

                cameFrom[neighbor] = current;
                dist[neighbor] = nd;
                queue.Enqueue(neighbor);
            }
        }

        if (!cameFrom.ContainsKey(goal)) return false;

        path = new List<Tile>();
        for (Tile t = goal; t != null; t = cameFrom[t]) path.Add(t);
        path.Reverse();
        return true;
    }

    /// <summary>BFS che ignora ostacoli e occupanti: usato dal salto.</summary>
    public List<Tile> GetTilesInRangeIgnoringObstacles(Tile start, int maxDistance)
    {
        var result = new List<Tile>();
        if (start == null) return result;

        var visited = new HashSet<Tile>();
        var queue = new Queue<(Tile tile, int dist)>();
        queue.Enqueue((start, 0));
        visited.Add(start);

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            result.Add(current);
            if (dist >= maxDistance) continue;

            foreach (Tile n in GetNeighbors(current))
            {
                if (n == null || visited.Contains(n)) continue;
                visited.Add(n);
                queue.Enqueue((n, dist + 1));
            }
        }
        return result;
    }

    public List<Tile> GetReachableTiles(Tile start, int maxDistance, Unit mover = null)
    {
        var result = new List<Tile>();
        if (start == null) return result;

        var visited = new HashSet<Tile>();
        var queue = new Queue<(Tile tile, int dist)>();
        queue.Enqueue((start, 0));
        visited.Add(start);

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            result.Add(current);

            if (dist >= maxDistance) continue;

            foreach (Tile n in GetNeighbors(current))
            {
                if (n == null || !n.IsWalkable) continue;
                if (!CanStep(current, n)) continue;
                if (visited.Contains(n)) continue;

                // Ignora alleati del mover
                if (mover != null && n.Occupant != null && n.Occupant.Faction == mover.Faction)
                    continue;

                visited.Add(n);
                queue.Enqueue((n, dist + 1));
            }
        }

        return result;
    }

    IEnumerable<Tile> GetNeighbors(Tile tile)
    {
        if (TryGetTile(tile.Coord + Vector2Int.right, out var r)) yield return r;
        if (TryGetTile(tile.Coord + Vector2Int.left, out var l)) yield return l;
        if (TryGetTile(tile.Coord + Vector2Int.up, out var u)) yield return u;
        if (TryGetTile(tile.Coord + Vector2Int.down, out var d)) yield return d;
    }

    public List<Tile> GetReachableTiles(Tile start, int maxDistance)
    {
        var result = new List<Tile>();
        if (start == null) return result;

        var visited = new HashSet<Tile>();
        var queue = new Queue<(Tile tile, int dist)>();
        queue.Enqueue((start, 0));
        visited.Add(start);

        while (queue.Count > 0)
        {
            var (current, dist) = queue.Dequeue();
            result.Add(current);

            if (dist >= maxDistance) continue;

            foreach (Tile n in GetNeighbors(current))
            {
                if (n == null || !n.IsWalkable) continue;
                if (!CanStep(current, n)) continue; // [MODIFICA] stessa regola di TryGetPath
                if (visited.Contains(n)) continue;
                visited.Add(n);
                queue.Enqueue((n, dist + 1));
            }
        }

        return result;
    }

    //si può passare da 'from' a 'to' (adiacenti)? Confronta i bordi che si toccano
    public bool CanStep(Tile from, Tile to)
    {
        if (to.SlopeAngle > maxWalkableSlope) return false;

        Vector2Int dir = to.Coord - from.Coord;
        float fromEdge = from.GetEdgeHeight(dir);
        float toEdge = to.GetEdgeHeight(-dir);
        return Mathf.Abs(fromEdge - toEdge) <= maxStepHeight + 0.001f;
    }

    /// <summary>
    /// Sostituisce oldTile con newTile nella griglia, mantenendo la stessa Coord.
    /// Usato da TileTransformCard. Non tocca gli occupanti né il GridMover:
    /// se ne occupa il chiamante.
    /// </summary>
    public void ReplaceTile(Tile oldTile, Tile newTile)
    {
        if (oldTile == null || newTile == null) return;

        // ADATTA alla struttura interna. Se usi Dictionary<Vector2Int, Tile>:
        tiles[oldTile.Coord] = newTile;

        // Se newTile non è ancora indicizzato (perché il prefab non si auto-registra),
        // registralo qui:
        // tiles[newTile.Coord] = newTile;

        Debug.Log($"[TileManager] Replace {oldTile.Coord} → {newTile.name}");
    }

    /// <summary>
    /// Deregistra una tile dalla griglia. Utile se il prefab nuovo si auto-registra
    /// in Awake e vuoi solo rimuovere quella vecchia prima del Destroy.
    /// </summary>
    public void UnregisterTile(Tile tile)
    {
        if (tile == null) return;
        tiles.Remove(tile.Coord);
        Debug.Log($"[TileManager] Unregister {tile.Coord}");
    }

    /// <summary>
    /// Tile che approssimano la linea retta start→goal (DDA).
    /// Include start e goal. Usato dall'anteprima del salto.
    /// Non filtra ostacoli né occupanti: mostra esattamente ciò che il salto attraversa.
    /// </summary>
    public List<Tile> GetLineTiles(Tile start, Tile goal)
    {
        var result = new List<Tile>();
        if (start == null || goal == null) return result;

        int x0 = start.Coord.x, y0 = start.Coord.y;
        int x1 = goal.Coord.x, y1 = goal.Coord.y;

        int dx = Mathf.Abs(x1 - x0);
        int dy = Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx - dy;

        int guard = dx + dy + 2;
        while (guard-- > 0)
        {
            if (TryGetTile(new Vector2Int(x0, y0), out Tile t) && t != null)
                result.Add(t);

            if (x0 == x1 && y0 == y1) break;

            int e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }

        return result;
    }

    /// <summary>
    /// Tile in linea retta a partire da origin (esclusa), nella direzione data, fino a maxDistance.
    /// Usato da LineStrikeAttack.
    /// </summary>
    public List<Tile> GetTilesInLine(Tile origin, Vector2Int direction, int maxDistance)
    {
        var result = new List<Tile>();
        if (origin == null || direction == Vector2Int.zero) return result;

        Vector2Int c = origin.Coord + direction;
        for (int i = 0; i < maxDistance; i++)
        {
            if (!TryGetTile(c, out Tile t) || t == null) break;
            result.Add(t);
            c += direction;
        }
        return result;
    }

    /// <summary>
    /// True se from e to sono allineati (stessa row o column) e tutte le tile intermedie
    /// sono walkable (terreno calpestabile + nessun occupante).
    /// </summary>
    public bool HasLineOfSight(Tile from, Tile to)
    {
        if (from == null || to == null) return false;
        if (from == to) return true;

        Vector2Int delta = to.Coord - from.Coord;
        if (delta.x != 0 && delta.y != 0) return false;

        Vector2Int dir = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
        int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);

        Vector2Int c = from.Coord + dir;
        for (int i = 1; i < dist; i++)
        {
            if (!TryGetTile(c, out Tile t) || t == null) return false;
            if (!t.IsWalkable) return false;
            c += dir;
        }
        return true;
    }
}
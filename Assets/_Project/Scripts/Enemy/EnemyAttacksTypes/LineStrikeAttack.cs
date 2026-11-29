using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attacco speciale "raggio": colpisce tutte le tile in una direzione (row o column)
/// a partire dall'enemy. Va dichiarato un turno prima ed eseguito il turno successivo
/// SEMPRE, indipendentemente dalla presenza o meno del bersaglio originale.
/// </summary>
[CreateAssetMenu(menuName = "ScriptableObjects/Enemy/Attacks/Special Line Strike", fileName = "Atk_LineStrike")]
public class LineStrikeAttack : EnemyAttack
{
    [SerializeField, Min(0)] int damage = 2;
    [SerializeField, Min(1)] int maxDistance = 5;
    [SerializeField] bool canTargetRow = true;
    [SerializeField] bool canTargetColumn = true;

    public override bool IsSpecial => true;

    public override bool CanDeclare(Unit self, Tile from, IReadOnlyList<AttackTarget> targets, ISet<Tile> reserved)
        => FindDirection(self, from, targets, out _, out _);

    public override EnemyIntent BuildIntent(Unit self, Tile from, IReadOnlyList<AttackTarget> targets)
    {
        if (!FindDirection(self, from, targets, out var target, out var dir)) return default;
        return new EnemyIntent
        {
            attack = this,
            originTile = from,
            direction = dir,
            targetTile = target.HasValue ? target.Value.Tile : null,
            targetUnit = target.HasValue ? target.Value.Unit : null
        };
    }

    public override bool IsIntentStillValid(Unit self, EnemyIntent intent) => true; // colpisce sempre

    public override IEnumerator Execute(Unit self, EnemyIntent intent)
    {
        if (intent.originTile == null || intent.direction == Vector2Int.zero) yield break;

        int dmg = EnemyAiManager.HasInstance ? EnemyAiManager.Instance.ScaleDamage(damage) : damage;
        var tiles = TileManager.Instance.GetTilesInLine(intent.originTile, intent.direction, maxDistance);

        foreach (var t in tiles)
        {
            if (t == null) continue;

            // Unità
            var occ = t.Occupant;
            if (occ != null && occ.IsAlive && occ != self)
            {
                if (!canAttackEnemyUnit && occ.Faction == self.Faction) { /* skip alleati */ }
                else occ.Health.TakeDamage(dmg, self);
            }

            // Objective
            if (t.TryGetComponent<DestructibleTile>(out var dt) && dt.IsAlive)
            {
                if (dt.Owner != self.Faction) dt.TakeDamage(dmg, self);
            }

            yield return null;
        }
    }

    public override void DrawPreview(Unit self, EnemyIntent intent, LineRenderer line, Color color, float heightOffset)
    {
        if (line == null) return;
        if (intent.originTile == null || intent.direction == Vector2Int.zero) { line.positionCount = 0; return; }

        var tiles = TileManager.Instance.GetTilesInLine(intent.originTile, intent.direction, maxDistance);
        line.positionCount = 1 + tiles.Count;
        line.SetPosition(0, Lift(intent.originTile.transform.position, heightOffset));
        for (int i = 0; i < tiles.Count; i++)
            line.SetPosition(i + 1, Lift(tiles[i].transform.position, heightOffset));
        line.startColor = line.endColor = color;
    }

    bool FindDirection(Unit self, Tile from, IReadOnlyList<AttackTarget> targets, out AttackTarget? target, out Vector2Int dir)
    {
        target = null;
        dir = Vector2Int.zero;
        AttackTarget? best = null;
        Vector2Int bestDir = Vector2Int.zero;
        int bestDist = int.MaxValue;

        if (targets == null) return false;
        foreach (var t in targets)
        {
            if (t.Tile == null || !t.IsAlive) continue;
            if (t.Unit != null && t.Unit == self) continue;
            if (!canAttackEnemyUnit && t.Faction == self.Faction) continue;

            Vector2Int delta = t.Tile.Coord - from.Coord;
            if (delta.x != 0 && delta.y != 0) continue;
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            if (dist == 0 || dist > maxDistance) continue;

            bool isRow = delta.y == 0;
            bool isCol = delta.x == 0;
            if (isRow && !canTargetRow) continue;
            if (isCol && !canTargetColumn) continue;

            if (dist < bestDist)
            {
                bestDist = dist;
                best = t;
                bestDir = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            }
        }
        if (best == null) return false;
        target = best; dir = bestDir;
        return true;
    }
}
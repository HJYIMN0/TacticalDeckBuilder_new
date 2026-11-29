using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Attacco speciale "carica": si sposta sulla tile libera adiacente al bersaglio
/// (sul lato verso l'enemy) e infligge danno. Va dichiarato un turno prima.
/// Se all'esecuzione il bersaglio originale non è più valido:
///  - se un altro bersaglio valido esiste sulla stessa row/column → carica quello;
///  - altrimenti l'attacco si annulla e il nemico esegue un turno normale.
/// </summary>
[CreateAssetMenu(menuName = "ScriptableObjects/Enemy/Attacks/Special Charge", fileName = "Atk_Charge")]
public class ChargeAttack : EnemyAttack
{
    [SerializeField, Min(0)] int damage = 3;
    [SerializeField, Min(1)] int maxDistance = 6;

    public override bool IsSpecial => true;

    public override bool CanDeclare(Unit self, Tile from, IReadOnlyList<AttackTarget> targets, ISet<Tile> reserved)
        => FindCharge(self, from, targets, out _, out _);

    public override EnemyIntent BuildIntent(Unit self, Tile from, IReadOnlyList<AttackTarget> targets)
    {
        if (!FindCharge(self, from, targets, out var target, out var dest)) return default;
        return new EnemyIntent
        {
            attack = this,
            originTile = from,
            targetTile = target.HasValue ? target.Value.Tile : null,
            targetUnit = target.HasValue ? target.Value.Unit : null,
            chargeDestination = dest
        };
    }

    public override bool IsIntentStillValid(Unit self, EnemyIntent intent)
        => FindCharge(self, self.Tile, EnemyAiManager.Instance.GetAttackTargets(self), out _, out _);

    public override IEnumerator Execute(Unit self, EnemyIntent intent)
    {
        var targets = EnemyAiManager.Instance.GetAttackTargets(self);
        if (!FindCharge(self, self.Tile, targets, out var target, out var dest))
        {
            Debug.Log($"[Charge] {self.name}: bersaglio perso, carica annullata");
            yield break;
        }

        int dmg = EnemyAiManager.HasInstance ? EnemyAiManager.Instance.ScaleDamage(damage) : damage;
        Debug.Log($"[Charge] {self.name} carica {target.Value.Tile.Coord} (dest {dest.Coord})");
        yield return self.Mover.ForceMoveTo(dest);
        if (target.HasValue && target.Value.IsAlive)
            target.Value.TakeDamage(dmg, self);
    }

    public override void DrawPreview(Unit self, EnemyIntent intent, LineRenderer line, Color color, float heightOffset)
    {
        if (line == null) return;
        if (intent.chargeDestination == null || self.Tile == null) { line.positionCount = 0; return; }

        line.positionCount = 2;
        line.SetPosition(0, Lift(self.Tile.transform.position, heightOffset));
        line.SetPosition(1, Lift(intent.chargeDestination.transform.position, heightOffset));
        line.startColor = line.endColor = color;
    }

    bool FindCharge(Unit self, Tile from, IReadOnlyList<AttackTarget> targets, out AttackTarget? target, out Tile destination)
    {
        target = null; destination = null;
        if (targets == null) return false;

        AttackTarget? best = null;
        Tile bestDest = null;
        int bestDist = int.MaxValue;

        foreach (var t in targets)
        {
            if (t.Tile == null || !t.IsAlive) continue;
            if (t.Unit != null && t.Unit == self) continue;
            if (!canAttackEnemyUnit && t.Faction == self.Faction) continue;

            Vector2Int delta = t.Tile.Coord - from.Coord;
            if (delta.x != 0 && delta.y != 0) continue;
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            if (dist == 0 || dist > maxDistance) continue;

            // Tile adiacente al player, lato verso l'enemy
            Vector2Int dir = new Vector2Int(System.Math.Sign(delta.x), System.Math.Sign(delta.y));
            Vector2Int adjCoord = t.Tile.Coord - dir;
            if (!TileManager.Instance.TryGetTile(adjCoord, out Tile adj) || adj == null) continue;
            if (!adj.IsWalkable) continue;

            if (dist < bestDist) { bestDist = dist; best = t; bestDest = adj; }
        }

        if (best == null) return false;
        target = best;
        destination = bestDest;
        return true;
    }
}
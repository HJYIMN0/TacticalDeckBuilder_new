using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Enemy/Attacks/Basic Ranged", fileName = "Atk_BasicRanged")]
public class BasicRangedAttack : EnemyAttack
{
    [SerializeField, Min(0)] int damage = 1;
    [SerializeField, Min(1)] int maxDistance = 3;
    [SerializeField] bool requireLineOfSight = true;

    public override bool CanDeclare(Unit self, Tile from, IReadOnlyList<AttackTarget> targets, ISet<Tile> reserved)
        => FindTarget(self, from, targets).HasValue;

    public override EnemyIntent BuildIntent(Unit self, Tile from, IReadOnlyList<AttackTarget> targets)
    {
        var t = FindTarget(self, from, targets);
        if (!t.HasValue) return default;
        return new EnemyIntent
        {
            attack = this,
            originTile = from,
            targetTile = t.Value.Tile,
            targetUnit = t.Value.Unit
        };
    }

    public override IEnumerator Execute(Unit self, EnemyIntent intent)
    {
        int dmg = EnemyAiManager.HasInstance ? EnemyAiManager.Instance.ScaleDamage(damage) : damage;
        // Stesso turno: rivalido per sicurezza
        IReadOnlyList<AttackTarget> targets = EnemyAiManager.HasInstance
            ? EnemyAiManager.Instance.GetAttackTargets(self)
            : new List<AttackTarget>();
        var t = FindTarget(self, self.Tile, targets);
        if (t.HasValue) t.Value.TakeDamage(dmg, self);
        yield break;
    }

    AttackTarget? FindTarget(Unit self, Tile from, IReadOnlyList<AttackTarget> targets)
    {
        if (targets == null) return null;
        AttackTarget? best = null;
        int bestHp = int.MaxValue;
        foreach (var t in targets)
        {
            if (t.Tile == null || !t.IsAlive) continue;
            if (t.Unit != null && t.Unit == self) continue;
            if (t.Faction == self.Faction) continue;
            Vector2Int delta = t.Tile.Coord - from.Coord;
            if (delta.x != 0 && delta.y != 0) continue;
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            if (dist == 0 || dist > maxDistance) continue;
            if (requireLineOfSight && !TileManager.Instance.HasLineOfSight(from, t.Tile)) continue;
            int hp = t.Unit != null ? t.Unit.Health.Current : 0;
            if (hp < bestHp) { bestHp = hp; best = t; }
        }
        return best;
    }
}
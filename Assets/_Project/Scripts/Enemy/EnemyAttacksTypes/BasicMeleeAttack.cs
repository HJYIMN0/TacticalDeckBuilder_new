using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Enemy/Attacks/Basic Melee", fileName = "Atk_BasicMelee")]
public class BasicMeleeAttack : EnemyAttack
{
    [SerializeField, Min(0)] int damage = 1;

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
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            if (dist != 1) continue; // solo adiacenza 4-direzionale
            int hp = t.Unit != null ? t.Unit.Health.Current : 0;
            if (hp < bestHp) { bestHp = hp; best = t; }
        }
        return best;
    }
}
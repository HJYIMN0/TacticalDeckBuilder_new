using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton che orchestra l'AI nemica: fornisce i target agli attacchi,
/// applica il moltiplicatore difficoltà e centralizza i punti d'estensione
/// per future strategie.
/// </summary>
public class EnemyAiManager : GenericSingleton<EnemyAiManager>
{
    public override bool IsDestroyedOnLoad() => true;
    public override bool ShouldDetatchFromParent() => true;

    [Header("Difficoltà")]
    [Tooltip("Moltiplicatore globale del danno inflitto dai nemici.")]
    [SerializeField, Range(0.5f, 3f)] float damageMultiplier = 1f;

    public float DamageMultiplier => damageMultiplier;
    public int ScaleDamage(int baseDamage) => Mathf.RoundToInt(baseDamage * damageMultiplier);

    /// <summary>
    /// Ritorna tutti i bersagli attaccabili per 'self': player + eventuali objective.
    /// Override per strategie personalizzate (es. ignorare gli objective, prioritizzare un bersaglio, ecc.).
    /// </summary>
    public virtual List<AttackTarget> GetAttackTargets(Unit self)
    {
        var result = new List<AttackTarget>();
        if (self == null) return result;

        // 1) Unità nemiche (non self.Faction)
        if (TurnManager.HasInstance)
        {
            foreach (var u in TurnManager.Instance.Units)
            {
                if (u == null || !u.IsAlive || u.Tile == null) continue;
                if (u.Faction == self.Faction) continue;
                result.Add(new AttackTarget { Tile = u.Tile, Unit = u });
            }
        }

        // 2) Objective (se presenti in scena)
        var objectives = Object.FindObjectsByType<ObjectiveTile>(FindObjectsInactive.Exclude);
        foreach (var o in objectives)
        {
            if (o == null || o.Tile == null) continue;
            if (o.Owner == self.Faction) continue;
            if (!ShouldConsiderObjective(self, o)) continue;
            result.Add(new AttackTarget { Tile = o.Tile, Objective = o });
        }

        return result;
    }

    /// <summary>Override per filtrare/ordinare gli objective in base a strategia personale.</summary>
    protected virtual bool ShouldConsiderObjective(Unit self, ObjectiveTile objective) => true;
}
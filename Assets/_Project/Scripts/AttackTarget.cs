using UnityEngine;

/// <summary>
/// Bersaglio unificato per gli attacchi: può essere una Unit oppure un ObjectiveTile.
/// Permette agli attacchi di danneggiare entrambi con la stessa API.
/// </summary>
public struct AttackTarget
{
    public Tile Tile;
    public Unit Unit;
    public ObjectiveTile Objective;

    public bool IsAlive
    {
        get
        {
            if (Unit != null) return Unit.IsAlive;
            if (Objective is DestructibleTile dt) return dt.IsAlive;
            return Objective != null;
        }
    }

    public Faction Faction
    {
        get
        {
            if (Unit != null) return Unit.Faction;
            if (Objective != null) return Objective.Owner;
            return Faction.Neutral;
        }
    }

    public void TakeDamage(int amount, Unit source)
    {
        if (Unit != null) Unit.Health.TakeDamage(amount, source);
        else if (Objective is DestructibleTile dt && dt.IsAlive) dt.TakeDamage(amount, source);
    }
}
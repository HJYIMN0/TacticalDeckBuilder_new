using UnityEngine;

/// <summary>
/// Payload di un attacco (basic o special). Per i basic viene creato ed eseguito
/// nello stesso turno; per gli special resta in coda un turno.
/// I campi non usati dal tipo di attacco restano a default.
/// </summary>
public struct EnemyIntent
{
    public EnemyAttack attack;

    /// <summary>Tile dell'enemy al momento della dichiarazione (line strike).</summary>
    public Tile originTile;

    /// <summary>Tile bersaglio principale (basic attacks, preview).</summary>
    public Tile targetTile;

    /// <summary>Unità bersaglio principale (null se objective).</summary>
    public Unit targetUnit;

    /// <summary>Direzione dell'attacco a linea (uno dei 4 versi di griglia).</summary>
    public Vector2Int direction;

    /// <summary>Tile di atterraggio del charge.</summary>
    public Tile chargeDestination;

    public bool IsValid => attack != null;
}
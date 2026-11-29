using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base per tutti gli attacchi nemici. ScriptableObject così ogni nemico può
/// referenziare i propri attacchi e configurarli via Inspector.
/// </summary>
public abstract class EnemyAttack : ScriptableObject
{
    [Header("Info")]
    public string attackName = "Attack";

    [Tooltip("Solo per attacchi speciali: se true, colpisce anche unità alleate " +
             "e di altre fazioni. Per gli attacchi base questo flag è ignorato.")]
    [SerializeField] protected bool canAttackEnemyUnit = false;

    public bool CanAttackEnemyUnit => canAttackEnemyUnit;

    public virtual bool IsSpecial => false;

    /// <summary>True se l'attacco può essere dichiarato dalla tile 'from'.</summary>
    public abstract bool CanDeclare(
        Unit self, Tile from,
        IReadOnlyList<AttackTarget> targets,
        ISet<Tile> reservedTiles);

    /// <summary>Costruisce l'intent da eseguire (immediato per i basic, memorizzato per gli special).</summary>
    public abstract EnemyIntent BuildIntent(
        Unit self, Tile from,
        IReadOnlyList<AttackTarget> targets);

    /// <summary>Esegue l'attacco.</summary>
    public abstract IEnumerator Execute(Unit self, EnemyIntent intent);

    /// <summary>Solo per special: l'intent dichiarato è ancora eseguibile?</summary>
    public virtual bool IsIntentStillValid(Unit self, EnemyIntent intent) => true;

    /// <summary>Disegna l'anteprima sull'IntentPreview (colore e spessore li decide chi chiama).</summary>
    public virtual void DrawPreview(Unit self, EnemyIntent intent, LineRenderer line, Color color, float heightOffset)
    {
        if (line != null) line.positionCount = 0;
    }

    protected static Vector3 Lift(Vector3 p, float h) => new Vector3(p.x, p.y + h, p.z);
}
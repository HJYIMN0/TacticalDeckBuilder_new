using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAiController : AbstractUnitController
{
    [Header("Timing")]
    [SerializeField] float actionDelay = 0.2f;
    [SerializeField] bool verboseLog = false;

    /// <summary>Attacco speciale in attesa di esecuzione (null se nessuno).</summary>
    public EnemyIntent? PendingSpecial { get; private set; }

    public event System.Action OnIntentChanged;
    void NotifyIntentChanged() => OnIntentChanged?.Invoke();

    /// <summary>Chiamato da TurnManager.Start(): reset di sicurezza, nessuna pre-dichiarazione.</summary>
    public void PreDeclareInitialIntent(Unit unit)
    {
        PendingSpecial = null;
        NotifyIntentChanged();
    }

    public override IEnumerator TakeTurn(Unit unit)
    {
        if (unit == null || !unit.IsAlive) yield break;

        var def = unit.Definition as EnemyDefinition;
        if (def == null)
        {
            Debug.LogError($"[EnemyAiController] {unit.name}: manca EnemyDefinition!", unit);
            yield break;
        }

        // 1) Se c'è uno special dichiarato: eseguilo (o annulla) e termina.
        if (PendingSpecial.HasValue)
        {
            var intent = PendingSpecial.Value;
            if (intent.attack != null && intent.attack.IsIntentStillValid(unit, intent))
            {
                if (verboseLog) Debug.Log($"[Enemy] {unit.name} esegue speciale {intent.attack.attackName}");
                yield return intent.attack.Execute(unit, intent);
                PendingSpecial = null;
                NotifyIntentChanged();
                yield break;
            }

            if (verboseLog) Debug.Log($"[Enemy] {unit.name} speciale non più valido: annullo e turno normale");
            PendingSpecial = null;
            NotifyIntentChanged();
        }

        // 2) Turno normale
        yield return ExecuteNormalTurn(unit, def);
    }

    IEnumerator ExecuteNormalTurn(Unit unit, EnemyDefinition def)
    {
        var targets = EnemyAiManager.HasInstance
            ? EnemyAiManager.Instance.GetAttackTargets(unit)
            : new List<AttackTarget>();
        if (targets.Count == 0) yield break;

        // a) Move (solo se nessun attacco base è dichiarabile dalla posizione attuale)
        bool canAttackNow = false;
        foreach (var atk in def.BasicAttacks)
        {
            if (atk != null && atk.CanDeclare(unit, unit.Tile, targets, null)) { canAttackNow = true; break; }
        }
        if (!canAttackNow)
        {
            yield return MoveTowardOptimal(unit, def, targets);
            if (unit == null || !unit.IsAlive) yield break;
            if (actionDelay > 0f) yield return new WaitForSeconds(actionDelay);
            targets = EnemyAiManager.Instance.GetAttackTargets(unit);
            if (targets.Count == 0) yield break;
        }

        // b) Basic attack (il primo dichiarabile vince)
        foreach (var atk in def.BasicAttacks)
        {
            if (atk == null) continue;
            if (!atk.CanDeclare(unit, unit.Tile, targets, null)) continue;
            var intent = atk.BuildIntent(unit, unit.Tile, targets);
            if (verboseLog) Debug.Log($"[Enemy] {unit.name} basic {atk.attackName}");
            yield return atk.Execute(unit, intent);
            if (actionDelay > 0f) yield return new WaitForSeconds(actionDelay);
            break;
        }
        if (unit == null || !unit.IsAlive) yield break;

        // c) Declare special (conclude sempre il turno)
        targets = EnemyAiManager.Instance.GetAttackTargets(unit);
        foreach (var atk in def.SpecialAttacks)
        {
            if (atk == null) continue;
            if (!atk.CanDeclare(unit, unit.Tile, targets, null)) continue;
            PendingSpecial = atk.BuildIntent(unit, unit.Tile, targets);
            if (verboseLog) Debug.Log($"[Enemy] {unit.name} dichiara {atk.attackName}");
            NotifyIntentChanged();
            break;
        }
    }

    IEnumerator MoveTowardOptimal(Unit unit, EnemyDefinition def, List<AttackTarget> targets)
    {
        if (def.MoveRange <= 0) yield break;
        Tile from = unit.Tile;
        if (from == null) yield break;

        // Bersaglio più vicino
        AttackTarget? nearest = null;
        int nearestDist = int.MaxValue;
        foreach (var t in targets)
        {
            if (t.Tile == null || !t.IsAlive) continue;
            int d = TileManager.Instance.GetDistance(from, t.Tile);
            if (d < nearestDist) { nearestDist = d; nearest = t; }
        }
        if (nearest == null) yield break;

        Tile best = null;
        int bestScore = int.MinValue;
        foreach (var t in TileManager.Instance.GetReachableTiles(from, def.MoveRange, unit))
        {
            if (t == from) continue;
            int score = 0;

            // Priorità: tile da cui parte uno special > tile da cui parte un basic > tile più vicina
            foreach (var atk in def.SpecialAttacks)
                if (atk != null && atk.CanDeclare(unit, t, targets, null)) { score += 10000; break; }
            foreach (var atk in def.BasicAttacks)
                if (atk != null && atk.CanDeclare(unit, t, targets, null)) { score += 1000; break; }
            score -= TileManager.Instance.GetDistance(t, nearest.Value.Tile);

            if (score > bestScore) { bestScore = score; best = t; }
        }

        if (best != null)
        {
            if (verboseLog) Debug.Log($"[Enemy] {unit.name} si muove verso {best.Coord}");
            yield return unit.Mover.TryMoveAtTiles(best, def.MoveRange);
        }
    }
}
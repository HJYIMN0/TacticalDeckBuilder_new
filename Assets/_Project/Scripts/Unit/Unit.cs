using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(GridMover))]
public class Unit : MonoBehaviour
{
    [Header("Definizione (opzionale)")]
    [SerializeField] UnitDefinition definition;

    [Header("Fallback (usati se definition == null)")]
    [SerializeField] Faction faction;
    [SerializeField] int initiative;

    GridMover mover;
    AbstractHealthManager health;
    AbstractUnitController controller;
    readonly List<UnitAbility> abilities = new();

    public Faction Faction => definition != null ? definition.faction : faction;
    public int Initiative => definition != null ? definition.initiative : initiative;
    public GridMover Mover => mover;
    public AbstractHealthManager Health => health;
    public AbstractUnitController Controller => controller;
    public IReadOnlyList<UnitAbility> Abilities => abilities;

    public bool IsAlive => health == null || health.IsAlive;
    public Tile Tile => mover != null ? mover.CurrentTile : null;
    UnitFeedback feedback;

    public UnitDefinition Definition => definition;
    public float MoveSpeed => definition != null ? definition.moveSpeed : 4f;
    public float StepDelay => definition != null ? definition.stepDelay : 0.08f;
    public float HopHeight => definition != null ? definition.hopHeight : 0.15f;

    public UnitFeedback Feedback
    {
        get
        {
            if (feedback == null) TryGetComponent(out feedback);
            return feedback;
        }
    }

    void Awake()
    {
        mover = GetComponent<GridMover>();
        health = GetComponent<AbstractHealthManager>();
        controller = GetComponent<AbstractUnitController>();

        if (definition != null)
        {
            abilities.AddRange(definition.abilities);
            if (health != null)
                health.Configure(definition.maxHp, definition.maxShield, definition.isShieldRenewable);
        }
        else
        {
            Debug.LogWarning($"[Unit] {name}: manca UnitDefinition!");
        }

        if (health != null)
            health.OnDied += HandleSelfDeath;
    }

    void HandleSelfDeath(AbstractHealthManager hm, Unit killer)
    {
        if (killer != null && killer != this)
            killer.NotifyUnitKilled(this);

        var t = Tile;
        if (t != null && t.Occupant == this)
        {
            t.SetOccupant(null);
            if (AreaManager.HasInstance)
                AreaManager.Instance.RecountAreasTouching(t, null);
        }

        foreach (var a in abilities) a.OnDeath(this);
    }

    public bool HasAbility<T>() where T : UnitAbility
    {
        foreach (var a in abilities) if (a is T) return true;
        return false;
    }

    public T GetAbility<T>() where T : UnitAbility
    {
        foreach (var a in abilities) if (a is T t) return t;
        return null;
    }

    public IEnumerator RunTurnStartAbilities()
    {
        foreach (var a in abilities)
            yield return a.OnTurnStart(this);
    }

    public void NotifyUnitKilled(Unit victim)
    {
        foreach (var a in abilities) a.OnUnitKilled(this, victim);
    }

    public void NotifyObjectiveDestroyed(DestructibleTile objective)
    {
        foreach (var a in abilities) a.OnObjectiveDestroyed(this, objective);
    }

    public void NotifyCardPlayed(CardData card)
    {
        foreach (var a in abilities) a.OnCardPlayed(this, card);
    }

    void OnDestroy()
    {
        if (health != null) health.OnDied -= HandleSelfDeath;
    }
}
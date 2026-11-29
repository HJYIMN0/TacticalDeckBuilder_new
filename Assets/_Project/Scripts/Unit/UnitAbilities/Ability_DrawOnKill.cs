using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Units/UnitsAbilities/Draw On Kill", fileName = "Ability_DrawOnKill")]
public class Ability_DrawOnKill : UnitAbility
{
    [SerializeField] int cardsToDraw = 1;

    public override void OnUnitKilled(Unit owner, Unit victim)
    {
        if (owner == null) return;
        if (!CanDrawFor(owner)) return;

        Debug.Log($"[Ability] {owner.name} uccide {victim?.name}: pesca {cardsToDraw}");
        DrawFor(owner);
    }

    public override void OnObjectiveDestroyed(Unit owner, DestructibleTile objective)
    {
        if (owner == null) return;
        if (!CanDrawFor(owner)) return;

        Debug.Log($"[Ability] {owner.name} distrugge {objective?.name}: pesca {cardsToDraw}");
        DrawFor(owner);
    }

    static bool CanDrawFor(Unit owner) => owner.Faction == Faction.Player;

    void DrawFor(Unit owner)
    {
        var pf = FindAnyObjectByType<PlayerFaction>();
        if (pf == null)
        {
            Debug.LogWarning("[Ability_DrawOnKill] PlayerFaction non trovata: impossibile pescare");
            return;
        }
        pf.DrawExtraCards(cardsToDraw);
    }
}
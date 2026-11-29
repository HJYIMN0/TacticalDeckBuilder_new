using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : AbstractUnitController
{
    [Header("Scene refs")]
    [SerializeField] TilePicker picker;
    [SerializeField] HandView handView;
    [SerializeField] PathPreview pathPreview;
    [SerializeField] UnitSelectorUI unitSelector;
    [SerializeField] TileHighlightController tileHighlight;
    [SerializeField] PlayerFaction faction;

    [Header("Behavior")]
    [Tooltip("Se true, appena selezionato un target valido la carta viene eseguita. " +
             "Se false serve ConfirmPlay().")]
    [SerializeField] bool autoConfirmOnSelection = true;

    [Header("Input")]
    [Tooltip("Reference all'azione che annulla la selezione della carta. " +
             "Assegnare dall'Inspector trascinando l'azione dall'Input Actions editor.")]
    [SerializeField] InputActionReference cancelSelection;

    public event Action<CardView> OnCardSelected;
    public event Action<Unit> OnUnitSelected;
    public event Action<Tile> OnTileSelected;
    public event Action OnConfirm;
    public event Action OnCancel;

    readonly PlayerTurnState state = new();
    List<Unit> factionUnits = new();
    bool endTurnRequested;
    bool pendingResolution;
    bool pendingFreeMove;
    Tile freeMoveDestination;

    public bool IsConfigured =>
        picker != null && handView != null &&
        unitSelector != null && faction != null;

    public override IEnumerator TakeTurn(Unit unit)
    {
        Debug.LogWarning("[Player] TakeTurn(Unit) deprecato. Il turno è di fazione.");
        yield break;
    }

    void HandleBonusCards(int count, IReadOnlyList<CardData> cards)
    {
        if (cards == null || cards.Count == 0) return;

        // Se stiamo risolvendo una carta, la risoluzione termina con un
        // state.Reset() che ripulisce la selezione. Le carte in mano restano valide.
        foreach (var c in cards)
            handView.SpawnAt(c, Vector2.down * 600f);

        StartCoroutine(handView.AnimateAllToHome());
    }

    // ===================================================================
    // Turno
    // ===================================================================
    public IEnumerator TakeFactionTurn(IReadOnlyList<Unit> units)
    {
        if (!IsConfigured)
        {
            Debug.LogError("[Player] Setup mancante", this);
            yield break;
        }

        factionUnits = units.Where(u => u != null && u.IsAlive).ToList();
        if (factionUnits.Count == 0) { Debug.LogWarning("[Player] Nessuna unità viva"); yield break; }

        state.ResetAll();
        endTurnRequested = false;
        pendingResolution = false;
        pendingFreeMove = false;
        freeMoveDestination = null;

        Debug.Log($"[Player] === Turno fazione Player | {factionUnits.Count} unità ===");

        faction.Energy.ResetForTurn();
        if (AreaManager.HasInstance)
            AreaManager.Instance.ApplyBonusesFor(Faction.Player, faction.Energy);

        faction.Deck.Draw(faction.DrawPerTurn);
        foreach (var c in faction.Deck.Hand)
            handView.SpawnAt(c, Vector2.down * 600f);
        yield return handView.AnimateAllToHome();

        unitSelector.ShowAll(factionUnits, u => u != null && u.IsAlive);
        SetActiveUnit(factionUnits[0]);
        EnterIdleMode();

        handView.CardClicked += HandleCardClicked;
        picker.TileClicked += HandleTileClicked;
        unitSelector.UnitSelected += HandleUnitSelected;
        TurnManager.Instance.EndTurnRequested += HandleEndTurnRequested;

        EnableCancelInput(true);

        while (!endTurnRequested)
        {
            yield return null;
            if (pendingResolution)
            {
                pendingResolution = false;
                yield return ResolvePending();
            }
            if (pendingFreeMove)
            {
                pendingFreeMove = false;
                yield return ResolveFreeMove();
            }
        }

        handView.CardClicked -= HandleCardClicked;
        picker.TileClicked -= HandleTileClicked;
        unitSelector.UnitSelected -= HandleUnitSelected;
        TurnManager.Instance.EndTurnRequested -= HandleEndTurnRequested;

        EnableCancelInput(false);

        // Cleanup fine turno (non chiamiamo CancelSelection/EnterIdleMode: il turno è finito)
        pendingFreeMove = false;
        freeMoveDestination = null;
        if (state.Card != null) state.Card.Deselect();
        if (pathPreview != null)
        {
            pathPreview.ClearCard();
            pathPreview.ClearAll();
        }
        if (tileHighlight != null)
        {
            tileHighlight.ClearAllHighlights();
            tileHighlight.SetSuspended(true);
        }
        unitSelector.Clear();

        var snapshot = new List<CardView>(handView.Views);
        foreach (var v in snapshot)
        {
            if (v == null) continue;
            faction.Deck.Discard(v.Card);
            yield return handView.AnimateDiscard(v);
        }

        state.ResetAll();
    }

    void HandleEndTurnRequested() => endTurnRequested = true;

    // ===================================================================
    // Input cancel (abilitato/disabilitato con il turno, mai hardcoded)
    // ===================================================================
    void EnableCancelInput(bool enable)
    {
        if (cancelSelection == null || cancelSelection.action == null)
        {
            if (enable)
                Debug.LogWarning("[Player] cancelSelection non assegnata in Inspector: " +
                                 "il tasto cancel non funzionerà", this);
            return;
        }

        if (enable)
        {
            cancelSelection.action.Enable();
            cancelSelection.action.performed += HandleCancelInput;
        }
        else
        {
            cancelSelection.action.performed -= HandleCancelInput;
            cancelSelection.action.Disable();
        }
    }

    void HandleCancelInput(InputAction.CallbackContext ctx)
    {
        if (state.Phase != PlayerTurnPhase.CardSelected) return;
        if (state.Card == null) return;
        CancelSelection();
    }

    // ===================================================================
    // Selezione unità (persistente, sempre attiva)
    // ===================================================================
    void SetActiveUnit(Unit unit)
    {
        if (unit == null) return;
        state.ActiveUnit = unit;

        unitSelector.SetActive(unit);
        if (pathPreview != null) pathPreview.SetUnit(unit);
        if (tileHighlight != null && unit.Mover != null)
            tileHighlight.SetActiveMover(unit.Mover);

        OnUnitSelected?.Invoke(unit);
    }

    void HandleUnitSelected(Unit unit)
    {
        if (unit == null || !unit.IsAlive) return;
        if (state.Phase == PlayerTurnPhase.Resolving) return;

        switch (state.Phase)
        {
            case PlayerTurnPhase.Idle:
                SetActiveUnit(unit);
                return;

            case PlayerTurnPhase.CardSelected:
                if (state.Card == null) return;

                switch (state.Card.Card.TargetMode)
                {
                    case CardTargeting.ExecutorAndTile:
                        SetActiveUnit(unit);
                        break;

                    case CardTargeting.UnitOnly:
                        state.TargetTile = unit.Tile;
                        pendingResolution = true;
                        break;

                    case CardTargeting.TileOnly:
                        SetActiveUnit(unit);
                        break;
                }
                return;
        }
    }

    // ===================================================================
    // Selezione carta
    // ===================================================================
    void HandleCardClicked(CardView view)
    {
        if (view == null || view.Card == null) return;
        if (state.Phase == PlayerTurnPhase.Resolving) return;

        if (state.Card == view) { CancelSelection(); return; }
        if (state.Card != null) state.Card.Deselect();

        state.Card = view;
        state.TargetTile = null;
        state.Phase = PlayerTurnPhase.CardSelected;
        view.Select();

        if (pathPreview != null) pathPreview.SetCard(view.Card);
        if (tileHighlight != null) tileHighlight.SetSuspended(false);
        OnCardSelected?.Invoke(view);
    }

    // ===================================================================
    // Click su tile
    // ===================================================================
    void HandleTileClicked(Tile tile)
    {
        if (tile == null) return;
        if (state.Phase == PlayerTurnPhase.Resolving) return;

        if (state.Phase == PlayerTurnPhase.Idle)
        {
            var occ = tile.Occupant;
            if (occ != null && occ.Faction == Faction.Player
                && factionUnits.Contains(occ) && occ.IsAlive)
            {
                SetActiveUnit(occ);
                EnterIdleMode();
                return;
            }

            // Free movement: tile diversa da quella corrente dell'unità attiva
            if (state.ActiveUnit != null && tile != state.ActiveUnit.Tile)
            {
                freeMoveDestination = tile;
                pendingFreeMove = true;
            }
            return;
        }

        if (state.Phase != PlayerTurnPhase.CardSelected || state.Card == null) return;

        var mode = state.Card.Card.TargetMode;

        if (mode == CardTargeting.UnitOnly)
        {
            var occ = tile.Occupant;
            if (occ != null && occ.Faction == Faction.Player
                && factionUnits.Contains(occ) && occ.IsAlive)
            {
                state.TargetTile = tile;
                pendingResolution = true;
            }
            return;
        }

        state.TargetTile = tile;
        OnTileSelected?.Invoke(tile);

        if (autoConfirmOnSelection) pendingResolution = true;
    }
    // ===================================================================
    // Conferma / Annulla
    // ===================================================================
    public void ConfirmPlay()
    {
        if (state.Card == null) return;
        if (state.Phase != PlayerTurnPhase.CardSelected) return;
        if (state.TargetTile == null) return;
        pendingResolution = true;
    }

    public void CancelSelection()
    {
        if (state.Card != null) state.Card.Deselect();
        if (pathPreview != null) pathPreview.ClearCard();

        var keepActive = state.ActiveUnit;
        state.Reset();
        state.ActiveUnit = keepActive;

        if (tileHighlight != null) tileHighlight.ClearAllHighlights();
        EnterIdleMode();
        OnCancel?.Invoke();
    }

    // ===================================================================
    // Risoluzione
    // ===================================================================
    IEnumerator ResolvePending()
    {
        var card = state.Card;
        if (card == null) yield break;

        var user = state.ActiveUnit;
        var targetTile = state.TargetTile;

        if (targetTile == null && card.Card.TargetMode == CardTargeting.UnitOnly && user != null)
            targetTile = user.Tile;

        if (!faction.Energy.CanSpend(card.Card.cost))
        {
            Debug.Log("[Player] Energia insufficiente");
            card.Shake();
            yield break;
        }

        var ctx = new CardContext
        {
            User = card.Card.TargetMode == CardTargeting.TileOnly ? null : user,
            TargetTile = targetTile,
            Energy = faction.Energy
        };

        if (!card.Card.IsValidTarget(ctx))
        {
            Debug.Log($"[Player] Target non valido per {card.Card.cardName}");
            card.Shake();
            yield break;
        }

        if (pathPreview != null) pathPreview.ClearCard();
        if (tileHighlight != null) tileHighlight.ClearAllHighlights();
        state.Phase = PlayerTurnPhase.Resolving;

        yield return card.Card.Play(ctx);

        faction.Deck.Discard(card.Card);
        yield return handView.AnimateDiscard(card);

        var keepActive = state.ActiveUnit;
        state.Reset();
        state.ActiveUnit = keepActive;

        if (tileHighlight != null) tileHighlight.ClearAllHighlights();
        EnterIdleMode();
        OnConfirm?.Invoke();
    }

    void EnterIdleMode()
    {
        if (state.ActiveUnit == null) return;

        if (tileHighlight != null)
        {
            tileHighlight.SetSuspended(false);
            int range = (faction != null && faction.Energy != null) ? faction.Energy.Current : 0;
            tileHighlight.SetMovementMode(range);
        }
        if (pathPreview != null) pathPreview.SetUnit(state.ActiveUnit);
    }

    IEnumerator ResolveFreeMove()
    {
        Tile destination = freeMoveDestination;
        freeMoveDestination = null;

        if (destination == null) yield break;
        if (state.ActiveUnit == null) yield break;

        Tile origin = state.ActiveUnit.Tile;
        if (origin == null || origin == destination) yield break;
        if (!destination.IsWalkable) yield break;

        int energyAvail = faction.Energy.Current;
        if (energyAvail <= 0)
        {
            Debug.Log("[Player] Free move: energia insufficiente");
            yield break;
        }

        if (!TileManager.Instance.TryGetPath(origin, destination, energyAvail, out var path, state.ActiveUnit))
        {
            Debug.Log($"[Player] Free move: nessun percorso valido verso {destination.Coord} (max {energyAvail} tile)");
            yield break;
        }

        int cost = path.Count - 1;
        if (cost <= 0) yield break;
        if (!faction.Energy.Spend(cost))
        {
            Debug.Log($"[Player] Free move: energia insufficiente ({energyAvail} < {cost})");
            yield break;
        }

        state.Phase = PlayerTurnPhase.Resolving;
        if (tileHighlight != null)
        {
            tileHighlight.ClearAllHighlights();
            tileHighlight.SetSuspended(true);
        }

        Debug.Log($"[Player] Free move {state.ActiveUnit.name} → {destination.Coord} (costo {cost} energy)");
        yield return state.ActiveUnit.Mover.TryMoveAtTiles(destination, cost);

        state.Phase = PlayerTurnPhase.Idle;
        EnterIdleMode();
    }
}
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerFaction : MonoBehaviour
{
    [SerializeField] DeckData startingDeck;
    [SerializeField, Min(1)] int drawPerTurn = 3;
    [SerializeField] PlayerEnergyController energyController;

    Deck deck;

    public Deck Deck => deck;
    public int DrawPerTurn => drawPerTurn;
    public IEnergyPool Energy => energyController.Pool;

    /// <summary>Notifica UI: (numero carte aggiunte, carte aggiunte in coda alla mano).</summary>
    public event Action<int, IReadOnlyList<CardData>> OnCardsDrawnBonus;

    void Awake()
    {
        deck = startingDeck != null
            ? new Deck(startingDeck.cards)
            : new Deck(new CardData[0]);

        if (energyController == null) energyController = GetComponent<PlayerEnergyController>();
        if (energyController == null)
            Debug.LogError("[PlayerFaction] PlayerEnergyController mancante sullo stesso GameObject", this);
    }

    /// <summary>
    /// Pesca carte extra durante il turno player (kill, conquiste, ecc.).
    /// Aggiunge alla mano condivisa e notifica la UI via OnCardsDrawnBonus.
    /// </summary>
    public void DrawExtraCards(int n)
    {
        if (deck == null || n <= 0) return;

        int before = deck.Hand.Count;
        deck.Draw(n);
        int added = deck.Hand.Count - before;
        if (added <= 0) return;

        var newly = new List<CardData>(added);
        for (int i = before; i < deck.Hand.Count; i++)
            newly.Add(deck.Hand[i]);

        Debug.Log($"[PlayerFaction] +{added} carte bonus (mano: {deck.Hand.Count})");
        OnCardsDrawnBonus?.Invoke(added, newly);
    }
}
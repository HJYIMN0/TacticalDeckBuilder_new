using UnityEngine;

/// <summary>
/// Anteprima visiva del solo attacco speciale dichiarato.
/// Line strike = polilinea rossa lungo la direzione del colpo.
/// Charge = freccia gialla nemico → destinazione di atterraggio.
/// </summary>
public class IntentPreview : MonoBehaviour
{
    [SerializeField] EnemyAiController enemy;
    [SerializeField] LineRenderer moveLine;
    [SerializeField] LineRenderer attackLine;
    [SerializeField] Color moveColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] Color attackColor = new Color(1f, 0.2f, 0.2f);
    [SerializeField] float heightOffset = 0.3f;

    void Awake()
    {
        if (enemy == null) enemy = FindAnyObjectByType<EnemyAiController>();
        if (enemy == null) { Debug.LogWarning("[IntentPreview] Nessun EnemyAiController"); return; }
        enemy.OnIntentChanged += Refresh;
    }

    void Start() => Refresh();

    void OnDestroy()
    {
        if (enemy != null) enemy.OnIntentChanged -= Refresh;
    }

    void Refresh()
    {
        Unit self = enemy != null ? enemy.GetComponent<Unit>() : null;
        if (self == null || self.Tile == null) { HideAll(); return; }
        if (!enemy.PendingSpecial.HasValue) { HideAll(); return; }

        var intent = enemy.PendingSpecial.Value;
        if (intent.attack == null) { HideAll(); return; }

        // Route verso il renderer giusto in base al tipo
        if (intent.attack is ChargeAttack)
        {
            Hide(attackLine);
            intent.attack.DrawPreview(self, intent, moveLine, moveColor, heightOffset);
        }
        else
        {
            Hide(moveLine);
            intent.attack.DrawPreview(self, intent, attackLine, attackColor, heightOffset);
        }
    }

    void Hide(LineRenderer line) { if (line != null) line.positionCount = 0; }
    void HideAll() { Hide(moveLine); Hide(attackLine); }
}
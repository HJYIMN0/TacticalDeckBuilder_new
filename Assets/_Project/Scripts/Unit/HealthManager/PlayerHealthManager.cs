using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerHealthManager : AbstractHealthManager
{
    private TurnManager _turnManager;

    public override void Start()
    {
        base.Start();
        _turnManager = TurnManager.Instance;
    }
    protected override void Die()
    {
        Debug.Log($"[Health] {name} muore");

        if (_turnManager == null)
        {
            _turnManager = TurnManager.Instance;
        }

        Unit unit = GetComponent<Unit>();

        // Libera la tile
        if (unit != null && unit.Mover != null && unit.Mover.CurrentTile != null)
            unit.Mover.CurrentTile.SetOccupant(null);

        // Deregistra dal TurnManager
        if (unit != null && TurnManager.HasInstance)
            TurnManager.Instance.Unregister(unit);

        Destroy(this.gameObject);

        if (TurnManager.Instance.Units.Count > 0) return;

        HandleGameOver();
    }

    public void HandleGameOver()
    {
        //Per ora resettiamo la scena, in futuro questa funzione avrà lo scopo di gestire il game over
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}

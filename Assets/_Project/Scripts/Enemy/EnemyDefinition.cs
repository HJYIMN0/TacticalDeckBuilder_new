using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/Units/Enemy Definition", fileName = "Enemy_")]
public class EnemyDefinition : UnitDefinition
{
    [Header("Enemy: Movimento")]
    [Tooltip("Raggio massimo di movimento in tile per turno (0 = statico).")]
    [SerializeField, Min(0)] int moveRange = 3;

    [Header("Enemy: Attacchi base")]
    [Tooltip("Attacchi eseguiti ogni turno se possibile (melee/ranged).")]
    [SerializeField] List<EnemyAttack> basicAttacks = new();

    [Header("Enemy: Attacchi speciali")]
    [Tooltip("Attacchi dichiarati un turno e risolti il successivo.")]
    [SerializeField] List<EnemyAttack> specialAttacks = new();

    public int MoveRange => moveRange;
    public IReadOnlyList<EnemyAttack> BasicAttacks => basicAttacks;
    public IReadOnlyList<EnemyAttack> SpecialAttacks => specialAttacks;
}
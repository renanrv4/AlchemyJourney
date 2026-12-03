using System;
using UnityEngine;

// Nível do personagem: cada inimigo derrotado dá XP; subir de nível aumenta vida e dano.
// Adicionado sozinho pelo PlayerHealth. Para ajustar os valores no Inspector,
// adicione este componente ao Player.
//
// Para outros sistemas (ex.: árvore de habilidades):
//   level.Level            nível atual (começa em 1)
//   level.HasLevel(5)      já chegou no nível 5?
//   level.LeveledUp += ... avisa a cada nível ganho, com o número do novo nível
[RequireComponent(typeof(PlayerHealth))]
public class PlayerLevel : MonoBehaviour
{
    [Header("Experiência")]
    [SerializeField] private int maxLevel = 30;
    [Tooltip("XP para ir do nível 1 ao 2.")]
    [SerializeField] private int firstLevelXp = 12;
    [Tooltip("Quanto de XP cada nível seguinte pede a mais que o anterior.")]
    [SerializeField] private int xpGrowthPerLevel = 8;

    [Header("Bônus por nível")]
    [SerializeField] private float healthPerLevel = 8f;
    [Tooltip("+% de dano da espada por nível (0.05 = +5% do dano base).")]
    [SerializeField] private float damagePerLevel = 0.05f;
    [Tooltip("Cura extra ao subir de nível, como fração da vida máxima (além da vida ganha).")]
    [SerializeField, Range(0f, 1f)] private float healOnLevelUp = 0.1f;

    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }   // XP acumulada dentro do nível atual
    public bool IsMaxLevel => Level >= maxLevel;
    public int XpToNextLevel => firstLevelXp + xpGrowthPerLevel * (Level - 1);
    public float DamageMultiplier => 1f + damagePerLevel * (Level - 1);

    public event Action Changed;          // XP ou nível mudou (interface)
    public event Action<int> LeveledUp;   // novo nível

    private PlayerHealth health;

    private void Awake()
    {
        health = GetComponent<PlayerHealth>();
    }

    private void OnEnable()
    {
        Enemy.Killed += OnEnemyKilled;
    }

    private void OnDisable()
    {
        Enemy.Killed -= OnEnemyKilled;
    }

    public bool HasLevel(int required)
    {
        return Level >= required;
    }

    public void AddXp(int amount)
    {
        if (amount <= 0 || IsMaxLevel || health.IsDead)
            return;

        Xp += amount;
        bool leveled = false;

        // um chefe pode dar XP para mais de um nível de uma vez
        while (!IsMaxLevel && Xp >= XpToNextLevel)
        {
            Xp -= XpToNextLevel;
            LevelUp();
            leveled = true;
        }

        if (IsMaxLevel)
            Xp = 0;

        if (leveled)
            Celebrate();

        Changed?.Invoke();
    }

    private void OnEnemyKilled(Enemy enemy)
    {
        AddXp(enemy.XpReward);
    }

    private void LevelUp()
    {
        Level++;
        health.IncreaseMaxHealth(healthPerLevel);
        health.Heal(healthPerLevel + health.MaxHealth * healOnLevelUp);
        LeveledUp?.Invoke(Level);
    }

    private void Celebrate()
    {
        Color gold = new Color(1f, 0.85f, 0.35f, 1f);
        DamageNumber.SpawnText(transform.position + Vector3.up * 2f, "Nível " + Level + "!", gold, 1.1f, 1.8f);
        DangerZone.Burst(transform.position, 1.4f, gold, 0.45f);
        Sound.Play("upgrade");
    }

    // Para testar: no Play, clique nos 3 pontinhos do componente e escolha esta opção.
    [ContextMenu("TESTE: +1 nível")]
    private void CheatLevelUp()
    {
        AddXp(XpToNextLevel - Xp);
    }
}

using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// Coloque este script no GameObject do Player (junto com o ReagentInventory).
// Ele guarda o nível e o cooldown de cada poder, cobra o upgrade em reagentes
// e dispara o poder quando o jogador aperta a tecla (1, 2, 3...) ou clica no slot.
public class PowerManager : MonoBehaviour
{
    [SerializeField] private ReagentInventory inventory;
    [SerializeField] private PowerData[] powers;

    private int[] levels;
    private float[] cooldownRemaining;

    // avisa a interface quando algo muda (upgrade)
    public event Action OnPowersChanged;

    public ReagentInventory Inventory => inventory;
    public int PowerCount => powers != null ? powers.Length : 0;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponentInChildren<ReagentInventory>();

        if (inventory == null)
            Debug.LogError("PowerManager: não achei um ReagentInventory. Adicione ao Player.");

        if (powers == null)
            powers = new PowerData[0];

        // tira slots vazios da lista para não dar erro
        if (powers.Any(p => p == null))
        {
            Debug.LogWarning("PowerManager: existe um slot vazio na lista Powers, ele foi ignorado.");
            powers = powers.Where(p => p != null).ToArray();
        }

        levels = new int[powers.Length];
        cooldownRemaining = new float[powers.Length];

        for (int i = 0; i < levels.Length; i++)
            levels[i] = 1;
    }

    private void Update()
    {
        // jogo pausado (janela de poderes aberta): nada anda
        if (Time.timeScale == 0f)
            return;

        for (int i = 0; i < cooldownRemaining.Length; i++)
        {
            if (cooldownRemaining[i] > 0f)
                cooldownRemaining[i] = Mathf.Max(0f, cooldownRemaining[i] - Time.deltaTime);
        }

        if (Keyboard.current == null)
            return;

        // teclas 1 a 9 usam o poder do slot correspondente
        for (int i = 0; i < powers.Length && i < 9; i++)
        {
            if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
                TryUse(i);
        }
    }

    // ---------- consultas (a interface usa estas) ----------

    public PowerData GetPower(int index)
    {
        return IsValid(index) ? powers[index] : null;
    }

    public int GetLevel(int index)
    {
        return IsValid(index) ? levels[index] : 0;
    }

    public bool IsMaxLevel(int index)
    {
        return IsValid(index) && levels[index] >= powers[index].maxLevel;
    }

    public float GetDamage(int index)
    {
        return IsValid(index) ? powers[index].GetDamage(levels[index]) : 0f;
    }

    public float GetCooldown(int index)
    {
        return IsValid(index) ? powers[index].GetCooldown(levels[index]) : 0f;
    }

    public float GetCooldownRemaining(int index)
    {
        return IsValid(index) ? cooldownRemaining[index] : 0f;
    }

    public bool IsReady(int index)
    {
        return IsValid(index) && cooldownRemaining[index] <= 0f;
    }

    // quanto de cada reagente custa para ir ao próximo nível
    public void GetUpgradeCost(int index, out int firstAmount, out int secondAmount)
    {
        firstAmount = 0;
        secondAmount = 0;

        if (!IsValid(index))
            return;

        firstAmount = powers[index].GetFirstCost(levels[index]);
        secondAmount = powers[index].GetSecondCost(levels[index]);
    }

    public bool CanAffordUpgrade(int index)
    {
        if (!IsValid(index) || inventory == null)
            return false;

        GetUpgradeCost(index, out int first, out int second);
        PowerData data = powers[index];

        // se os dois reagentes forem o mesmo tipo, precisa ter a soma
        if (data.firstReagent == data.secondReagent)
            return inventory.HasReagent(data.firstReagent, first + second);

        return inventory.HasReagent(data.firstReagent, first)
            && inventory.HasReagent(data.secondReagent, second);
    }

    // ---------- ações ----------

    public bool TryUpgrade(int index)
    {
        if (!IsValid(index) || IsMaxLevel(index) || !CanAffordUpgrade(index))
            return false;

        GetUpgradeCost(index, out int first, out int second);
        PowerData data = powers[index];

        inventory.ConsumeReagent(data.firstReagent, first);
        inventory.ConsumeReagent(data.secondReagent, second);

        levels[index]++;

        // se o novo cooldown for menor, o que falta nunca passa dele
        cooldownRemaining[index] = Mathf.Min(cooldownRemaining[index], GetCooldown(index));

        OnPowersChanged?.Invoke();
        return true;
    }

    public bool TryUse(int index)
    {
        if (Time.timeScale == 0f || !IsReady(index))
            return false;

        PowerData data = powers[index];

        if (data.effectPrefab == null)
        {
            Debug.LogWarning($"O poder '{data.powerName}' não tem Effect Prefab.");
            return false;
        }

        PowerEffect effect = Instantiate(data.effectPrefab, transform.position, Quaternion.identity);
        effect.Activate(transform, GetDamage(index));

        cooldownRemaining[index] = GetCooldown(index);
        return true;
    }

    private bool IsValid(int index)
    {
        return levels != null && index >= 0 && index < levels.Length;
    }

    // Para testar sem precisar coletar: no Play, clique nos 3 pontinhos do
    // componente PowerManager e escolha esta opção.
    [ContextMenu("TESTE: +20 de cada reagente")]
    private void CheatGiveReagents()
    {
        if (inventory == null)
            return;

        foreach (ReagentType type in Enum.GetValues(typeof(ReagentType)))
            inventory.AddReagent(type, 20);
    }
}

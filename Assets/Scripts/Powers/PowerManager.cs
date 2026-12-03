using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Coloque este script no GameObject do Player (junto com o ReagentInventory).
// Ele guarda o nível e o cooldown de cada poder, cobra o upgrade em reagentes
// e dispara o poder quando o jogador aperta a tecla (1, 2, 3...) ou clica no slot.
public class PowerManager : MonoBehaviour
{
    [SerializeField] private ReagentInventory inventory;
    [SerializeField] private PowerData[] powers;
    [Header("Teste (remover na Fase 4)")]
    [SerializeField] private SkillNode debugNode;

    private readonly List<int> unlockedPowers = new List<int>();
    private readonly HashSet<SkillNode> purchasedNodes = new HashSet<SkillNode>();
    private int[] levels;
    private float[] cooldownRemaining;
    private PlayerAim aim;
    private LandingIndicator landingIndicator;
    private int armedIndex = -1; // poder de área esperando o 2º aperto (-1 = nenhum)
    // avisa a interface quando algo muda (upgrade)
    public event Action OnPowersChanged;

    public ReagentInventory Inventory => inventory;
    public int PowerCount => powers != null ? powers.Length : 0;

    private void Awake()
    {
        aim = GetComponent<PlayerAim>();
        
        if (aim == null)    
            aim = gameObject.AddComponent<PlayerAim>();
        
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
            levels[i] = 0;

        landingIndicator = LandingIndicator.Create();
    }

    private void Update()
    {   
        UpdateLandingIndicator();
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

        // teclas 1 a 9 (ou teclado numérico) usam o poder do slot; Q, E, R, F também (perto do WASD)
        for (int i = 0; i < unlockedPowers.Count && i < 9; i++)
        {
            bool pressed =
                Keyboard.current[Key.Digit1 + i].wasPressedThisFrame ||
                Keyboard.current[Key.Numpad1 + i].wasPressedThisFrame ||
                (i < AltKeys.Length && Keyboard.current[AltKeys[i]].wasPressedThisFrame);

            if (pressed)
                TryUseSlot(i);
        }
    }

    private static readonly Key[] AltKeys = { Key.Q, Key.E, Key.R, Key.F };

    // texto do atalho mostrado na barra: "1 Q", "2 E"...
    public static string KeyLabel(int slot)
    {
        if (slot >= 9) return "";
        string digit = (slot + 1).ToString();
        return slot < AltKeys.Length ? digit + " " + AltKeys[slot] : digit;
    }

    // slot = posição na barra (ordem de compra), não a posição na lista de poderes
    public bool TryUseSlot(int slot)
    {
        return slot >= 0 && slot < unlockedPowers.Count && TryUse(unlockedPowers[slot]);
    }

    // ---------- consultas (a interface usa estas) ----------

    public int UnlockedPowerCount => unlockedPowers.Count;

    public PowerData GetUnlockedPower(int index)
    {
        if (index < 0 || index >= unlockedPowers.Count)
            return null;

        return powers[unlockedPowers[index]];
    }

    public int GetUnlockedPowerLevel(int index)
    {
        if (index < 0 || index >= unlockedPowers.Count)
            return 0;

        return levels[unlockedPowers[index]];
    }

    public float GetUnlockedCooldown(int index)
    {
        return index >= 0 && index < unlockedPowers.Count
            ? GetCooldown(unlockedPowers[index])
            : 0f;
    }

    public float GetUnlockedCooldownRemaining(int index)
    {
        return index >= 0 && index < unlockedPowers.Count
            ? GetCooldownRemaining(unlockedPowers[index])
            : 0f;
    }

    public bool IsUnlockedPowerReady(int index)
    {
        return index >= 0 && index < unlockedPowers.Count
            && IsReady(unlockedPowers[index]);
    }

    public PowerData GetPower(int index)
    {
        return IsValid(index) ? powers[index] : null;
    }

    public int GetLevel(int index)
    {
        return IsValid(index) ? levels[index] : 0;
    }

    public bool IsUnlocked(int index)
    {
        return IsValid(index) && levels[index] > 0;
    }
    
    public bool IsMaxLevel(int index)
    {
        return IsValid(index) && levels[index] >= powers[index].maxLevel;
    }

    // soma os bônus dos nós comprados na árvore deste poder
    public PowerModifiers GetModifiers(int index)
    {
        PowerModifiers total = new PowerModifiers();

        if (!IsValid(index) || powers[index].nodes == null)
            return total;

        foreach (SkillNode node in powers[index].nodes)
            if (node != null && purchasedNodes.Contains(node))
                total += node.modifiers;

        return total;
    }

    public float GetDamage(int index)
    {
        if (!IsValid(index)) return 0f;
        return powers[index].GetDamage(levels[index]) * (1f + GetModifiers(index).damage);
    }

    public float GetCooldown(int index)
    {
        if (!IsValid(index)) return 0f;
        float reduction = Mathf.Clamp(GetModifiers(index).cooldown, 0f, 0.9f); // nunca chega a 0
        return powers[index].GetCooldown(levels[index]) * (1f - reduction);
    }

    public float GetRadiusMultiplier(int index)
    {
        if (!IsValid(index)) return 1f;
        return powers[index].GetRadiusMultiplier(levels[index]) * (1f + GetModifiers(index).radius);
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

    public bool CanAffordPurchase(int index)
    {
        if (!IsValid(index) || IsUnlocked(index) || inventory == null || powers[index].fusionOnly)
            return false;

        PowerData data = powers[index];

        int first = data.GetFirstCost(0);
        int second = data.GetSecondCost(0);

        if (data.firstReagent == data.secondReagent)
            return inventory.HasReagent(data.firstReagent, first + second);

        return inventory.HasReagent(data.firstReagent, first)
            && inventory.HasReagent(data.secondReagent, second);
    }

    public bool CanAffordUpgrade(int index)
    {
        if (!IsValid(index) || inventory == null)
            return false;
        if (!IsUnlocked(index) || inventory == null)
            return false;
        GetUpgradeCost(index, out int first, out int second);
        PowerData data = powers[index];

        // se os dois reagentes forem o mesmo tipo, precisa ter a soma
        if (data.firstReagent == data.secondReagent)
            return inventory.HasReagent(data.firstReagent, first + second);

        return inventory.HasReagent(data.firstReagent, first)
            && inventory.HasReagent(data.secondReagent, second);
    }
    // raio onde o poder cai (0 = não é de área); já inclui os bônus da árvore
    private float GetLandingRadius(int index)
    {
        PowerEffect prefab = powers[index].effectPrefab;
        return prefab != null ? prefab.LandingRadius * GetRadiusMultiplier(index) : 0f;
    }

    // o mesmo cálculo para o anel e para o lançamento de verdade
    private Vector2 GetAimPoint(int index)
    {
        float landing = GetLandingRadius(index);
        return landing > 0f
            ? aim.GetAutoAimPoint(powers[index].castRange, landing)
            : aim.GetAutoAimPoint(powers[index].castRange);
    }

    private void UpdateLandingIndicator()
    {
        if (landingIndicator == null)
            return;

        // livro/pausa aberta ou o poder deixou de estar pronto: cancela a preparação
        if (Time.timeScale == 0f || (armedIndex >= 0 && !IsReady(armedIndex)))
            armedIndex = -1;

        if (armedIndex >= 0)
            landingIndicator.Show(GetAimPoint(armedIndex), GetLandingRadius(armedIndex));
        else
            landingIndicator.Hide();
    }
    // ---------- ações ----------

    public bool TryPurchase(int index)
    {
        if (!IsValid(index) || IsUnlocked(index) || inventory == null || powers[index].fusionOnly)
            return false;

        // Usamos o custo do nível 0 como custo de desbloqueio.
        int first = powers[index].GetFirstCost(0);
        int second = powers[index].GetSecondCost(0);

        PowerData data = powers[index];

        bool canAfford;

        if (data.firstReagent == data.secondReagent)
            canAfford = inventory.HasReagent(data.firstReagent, first + second);
        else
            canAfford =
                inventory.HasReagent(data.firstReagent, first) &&
                inventory.HasReagent(data.secondReagent, second);

        if (!canAfford)
            return false;

        inventory.ConsumeReagent(data.firstReagent, first);
        inventory.ConsumeReagent(data.secondReagent, second);

        Sound.Play("upgrade");
        Unlock(index);
        OnPowersChanged?.Invoke();
        return true;
    }

    public bool TryUpgrade(int index)
    {
        if (!IsUnlocked(index) || IsMaxLevel(index) || !CanAffordUpgrade(index))
            return false;

        GetUpgradeCost(index, out int first, out int second);
        PowerData data = powers[index];

        inventory.ConsumeReagent(data.firstReagent, first);
        inventory.ConsumeReagent(data.secondReagent, second);

        levels[index]++;
        Sound.Play("upgrade");
        AnnounceLevel(index, "nível " + levels[index] + "!");

        // se o novo cooldown for menor, o que falta nunca passa dele
        cooldownRemaining[index] = Mathf.Min(cooldownRemaining[index], GetCooldown(index));

        OnPowersChanged?.Invoke();
        return true;
    }

    public bool TryUse(int index)
    {
        if (!IsUnlocked(index) || Time.timeScale == 0f || !IsReady(index))
            return false;

        PowerData data = powers[index];

        if (data.effectPrefab == null)
        {
            Debug.LogWarning($"O poder '{data.powerName}' não tem Effect Prefab.");
            return false;
        }

        // poder de área: o 1º aperto só mostra o anel; o 2º aperto (mesma tecla) lança
        if (GetLandingRadius(index) > 0f && armedIndex != index)
        {
            armedIndex = index;
            Sound.Play("click");
            return false;
        }

        // lançando qualquer poder, a preparação acaba
        armedIndex = -1;

        PowerEffect effect = Instantiate(data.effectPrefab, transform.position, Quaternion.identity);
        effect.Activate(new CastContext
        {
            caster = transform,
            level = levels[index],
            damage = GetDamage(index),
            radiusMultiplier = GetRadiusMultiplier(index),
            aimDirection = aim.GetAutoAimDirection(data.castRange),
            aimPoint = GetAimPoint(index),
            durationMultiplier = 1f + GetModifiers(index).duration,
            extraCount = GetModifiers(index).extraCount,
        });

        cooldownRemaining[index] = GetCooldown(index);
        Sound.Play(data.castSound);
        return true;
    }

    // texto sobre o personagem (aparece quando o livro fecha, porque o tempo está parado)
    private void AnnounceLevel(int index, string suffix)
    {
        DamageNumber.SpawnText(transform.position + Vector3.up * 1.4f,
            powers[index].powerName + " " + suffix, new Color(1f, 0.85f, 0.35f, 1f), 0.8f, 2f);
    }

    // aprende o poder e dá a ele o próximo slot da barra
    private void Unlock(int index)
    {
        levels[index] = 1;
        AnnounceLevel(index, "aprendido! Tecla " + KeyLabel(unlockedPowers.Count).Replace(" ", " ou ")); // ainda não entrou na lista
        unlockedPowers.Add(index);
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
    [ContextMenu("TESTE: comprar Debug Node")]
    private void CheatBuyDebugNode()
    {
        if (debugNode == null)
        {
            Debug.LogWarning("Coloque um nó no campo Debug Node do PowerManager.");
            return;
        }

        bool bought = TryPurchaseNode(debugNode);
        Debug.Log(bought
            ? $"Comprou '{debugNode.nodeName}'."
            : $"Não comprou '{debugNode.nodeName}': já comprado={IsNodePurchased(debugNode)}, requisitos={ArePrerequisitesMet(debugNode)}, reagentes={CanAffordNode(debugNode)}");
    }
    // ---------- nós da árvore ----------

    public bool IsNodePurchased(SkillNode node)
    {
        return node != null && purchasedNodes.Contains(node);
    }

    public bool ArePrerequisitesMet(SkillNode node)
    {
        if (node == null)
            return false;

        if (node.requiredPowers != null)
            foreach (PowerData power in node.requiredPowers)
            {
                int index = Array.IndexOf(powers, power);
                if (index < 0 || GetLevel(index) < Mathf.Max(1, node.requiredLevel))
                    return false;
            }

        if (node.requiredNodes != null)
            foreach (SkillNode required in node.requiredNodes)
                if (required != null && !purchasedNodes.Contains(required))
                    return false;

        return true;
    }

    public bool CanAffordNode(SkillNode node)
    {
        return node != null && CanAfford(node.cost);
    }

    public bool CanPurchaseNode(SkillNode node)
    {
        return node != null && !IsNodePurchased(node) && ArePrerequisitesMet(node) && CanAffordNode(node);
    }

    public bool TryPurchaseNode(SkillNode node)
    {
        if (!CanPurchaseNode(node))
            return false;

        if (node.cost != null)
            foreach (ReagentCost c in node.cost)
                inventory.ConsumeReagent(c.type, c.amount);

        purchasedNodes.Add(node);
        Sound.Play("upgrade");

        int granted = node.grantsPower != null ? Array.IndexOf(powers, node.grantsPower) : -1;

        if (node.grantsPower != null && granted < 0)
            Debug.LogWarning($"O nó '{node.nodeName}' ensina '{node.grantsPower.powerName}', mas esse poder não está na lista Powers do PowerManager.");

        if (granted >= 0 && !IsUnlocked(granted))
            Unlock(granted);
        else
            DamageNumber.SpawnText(transform.position + Vector3.up * 1.4f,
                node.nodeName + "!", new Color(1f, 0.85f, 0.35f, 1f), 0.8f, 2f);

        // o cooldown novo pode ser menor que o que falta
        for (int i = 0; i < cooldownRemaining.Length; i++)
            cooldownRemaining[i] = Mathf.Min(cooldownRemaining[i], GetCooldown(i));

        OnPowersChanged?.Invoke();
        return true;
    }

// soma por tipo: dois itens do mesmo reagente precisam da soma
    private bool CanAfford(ReagentCost[] cost)
    {
        if (inventory == null)
            return false;
        if (cost == null)
            return true;

        Dictionary<ReagentType, int> totals = new Dictionary<ReagentType, int>();
        foreach (ReagentCost c in cost)
        {
            totals.TryGetValue(c.type, out int sum);
            totals[c.type] = sum + c.amount;
        }

        foreach (KeyValuePair<ReagentType, int> pair in totals)
            if (!inventory.HasReagent(pair.Key, pair.Value))
                return false;

        return true;
    }
}

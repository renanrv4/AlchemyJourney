using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Coloque este script no GameObject do Player (junto com o ReagentInventory).
// Guarda o nível, o cooldown e os nós da árvore de cada poder, cobra em reagentes,
// controla os espaços de poder (2 + 1 escolhido na bifurcação) e lança os poderes
// quando o jogador aperta a tecla (1, 2, 3... ou Q, E, R, F) ou clica no slot.
public class PowerManager : MonoBehaviour
{
    // situação de um nó da árvore, para a interface desenhar
    public enum NodeStatus
    {
        Purchased,    // já comprado
        Available,    // pode comprar agora
        CannotAfford, // falta reagente
        Locked,       // falta requisito (nível, tier anterior, poder)
        Sealed        // fechado por uma escolha (outro galho ou outra fusão)
    }

    // bifurcação do 3º espaço: só uma das duas opções por partida
    public enum ExtraSlot { None, Gold, Level }

    [SerializeField] private ReagentInventory inventory;
    [SerializeField] private PowerData[] powers;

    [Header("Espaços de poder")]
    [Tooltip("Quantos poderes dá para aprender antes de abrir o espaço extra.")]
    [SerializeField] private int baseSlots = 2;
    [Tooltip("Custo em Ouro da opção 'Ouro' da bifurcação.")]
    [SerializeField] private int goldSlotCost = 2;
    [Tooltip("Nível do jogador exigido pela opção 'Nível' da bifurcação.")]
    [SerializeField] private int levelSlotRequirement = 10;

    [Header("Árvore do Grimório")]
    [Tooltip("Asset com os galhos e todos os nós (Create > Alchemy > Grimoire Tree).")]
    [SerializeField] private GrimoireTreeData tree;
    [Tooltip("Tier onde começa a maestria: só UM galho por partida chega nele. 4 = só um galho passa do tier III.")]
    [SerializeField] private int masteryTier = 4;

    [Header("Teste (remover no fim da Fase 4)")]
    [SerializeField] private SkillNode[] debugNodes;

    private readonly List<int> unlockedPowers = new List<int>();
    private readonly HashSet<SkillNode> purchasedNodes = new HashSet<SkillNode>();
    private int[] levels;
    private float[] cooldownRemaining;
    private PlayerAim aim;
    private LandingIndicator landingIndicator;
    private int armedIndex = -1; // poder de área esperando o 2º aperto (-1 = nenhum)
    private ExtraSlot extraSlot = ExtraSlot.None;

    // avisa a interface quando algo muda (compra, upgrade, nó, espaço)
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

        if (tree == null)
            Debug.LogError("PowerManager: arraste o asset GrimoireTreeData para o campo Tree.");
        else
            foreach (SkillNode node in tree.AllNodes)
            {
                // o poder que o nó ensina ou melhora precisa estar na lista Powers
                PowerData needed = node.IsBranchNode ? node.power : node.IsFusion ? node.grantsPower : null;
                if (needed != null && IndexOf(needed) < 0)
                    Debug.LogWarning($"PowerManager: o nó '{node.name}' usa '{needed.powerName}', que não está na lista Powers.", node);
            }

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

    // ---------- consultas: barra ----------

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

    // ---------- consultas: poderes ----------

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
        return IsValid(index) && levels[index] >= SkillNode.MaxTier;
    }

    // soma os bônus dos nós comprados no galho deste poder
    public PowerModifiers GetModifiers(int index)
    {
        PowerModifiers total = new PowerModifiers();

        if (!IsValid(index) || tree == null)
            return total;

        foreach (SkillNode node in tree.BranchNodes(powers[index]))
            if (purchasedNodes.Contains(node))
                total += node.modifiers;

        return total;
    }

    public float GetDamage(int index)
    {
        return GetDamageAt(index, GetLevel(index));
    }

    public float GetCooldown(int index)
    {
        return GetCooldownAt(index, GetLevel(index));
    }

    // valor em um nível qualquer, com os bônus da árvore (o Grimório mostra "atual → próximo")
    public float GetDamageAt(int index, int level)
    {
        if (!IsValid(index)) return 0f;
        return powers[index].GetDamage(level) * (1f + GetModifiers(index).damage);
    }

    public float GetCooldownAt(int index, int level)
    {
        if (!IsValid(index)) return 0f;
        float reduction = Mathf.Clamp(GetModifiers(index).cooldown, 0f, 0.9f); // nunca chega a 0
        return powers[index].GetCooldown(level) * (1f - reduction);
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

    // ---------- espaços de poder ----------

    public int MaxPowers => baseSlots + (extraSlot != ExtraSlot.None ? 1 : 0);

    // poderes de fusão não ocupam espaço (vêm do nó, e só existe uma fusão por partida)
    public int LearnedPowerCount => unlockedPowers.Count(i => !powers[i].fusionOnly);

    public bool HasFreeSlot => LearnedPowerCount < MaxPowers;

    public ExtraSlot ChosenExtraSlot => extraSlot;
    public int GoldSlotCost => goldSlotCost;
    public int LevelSlotRequirement => levelSlotRequirement;

    public bool CanUnlockGoldSlot()
    {
        return extraSlot == ExtraSlot.None && inventory != null
            && inventory.HasReagent(ReagentType.Gold, goldSlotCost);
    }

    public bool CanUnlockLevelSlot()
    {
        return extraSlot == ExtraSlot.None && PlayerLevelBridge.IsAvailable
            && PlayerLevelBridge.Current >= levelSlotRequirement;
    }

    public bool TryUnlockGoldSlot()
    {
        if (!CanUnlockGoldSlot())
            return false;

        inventory.ConsumeReagent(ReagentType.Gold, goldSlotCost);
        ChooseExtraSlot(ExtraSlot.Gold);
        return true;
    }

    public bool TryUnlockLevelSlot()
    {
        if (!CanUnlockLevelSlot())
            return false;

        ChooseExtraSlot(ExtraSlot.Level);
        return true;
    }

    private void ChooseExtraSlot(ExtraSlot choice)
    {
        extraSlot = choice; // a outra opção fica fechada pelo resto da partida
        Sound.Play("upgrade");
        Announce("Novo espaço de poder!");
        OnPowersChanged?.Invoke();
    }

    // ---------- aprender poderes (só pelos nós da árvore) ----------

    // aprende o poder e dá a ele o próximo slot da barra
    private void Unlock(int index)
    {
        levels[index] = 1;
        AnnounceLevel(index, "aprendido! Tecla " + KeyLabel(unlockedPowers.Count).Replace(" ", " ou ")); // ainda não entrou na lista
        unlockedPowers.Add(index);
    }

    // ---------- nós da árvore ----------

    public GrimoireTreeData Tree => tree;
    public int MasteryTier => masteryTier;

    public NodeStatus GetNodeStatus(SkillNode node)
    {
        if (node == null)
            return NodeStatus.Locked;
        if (purchasedNodes.Contains(node))
            return NodeStatus.Purchased;
        if (IsSealed(node))
            return NodeStatus.Sealed;
        if (!ArePrerequisitesMet(node))
            return NodeStatus.Locked;

        return CanAfford(node.cost) ? NodeStatus.Available : NodeStatus.CannotAfford;
    }

    public bool IsNodePurchased(SkillNode node)
    {
        return node != null && purchasedNodes.Contains(node);
    }

    public bool CanPurchaseNode(SkillNode node)
    {
        return GetNodeStatus(node) == NodeStatus.Available;
    }

    // algum nó da árvore pode ser comprado agora? (aviso no HUD)
    public bool AnyNodeAvailable()
    {
        return tree != null && tree.AllNodes.Any(n => GetNodeStatus(n) == NodeStatus.Available);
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
        ApplyNode(node);

        // o cooldown novo pode ser menor que o que falta
        for (int i = 0; i < cooldownRemaining.Length; i++)
            cooldownRemaining[i] = Mathf.Min(cooldownRemaining[i], GetCooldown(i));

        OnPowersChanged?.Invoke();
        return true;
    }

    // o que o nó faz quando é comprado
    private void ApplyNode(SkillNode node)
    {
        switch (node.kind)
        {
            case SkillNode.NodeKind.Power:
            {
                int index = IndexOf(node.power);
                if (index >= 0 && !IsUnlocked(index))
                    Unlock(index);
                break;
            }

            case SkillNode.NodeKind.Upgrade:
            {
                // o nível do poder é o tier mais alto comprado no galho dele
                int index = IndexOf(node.power);
                if (index >= 0)
                {
                    levels[index] = Mathf.Max(levels[index], node.tier);
                    AnnounceLevel(index, "nível " + levels[index] + "!");
                }
                break;
            }

            case SkillNode.NodeKind.Fusion:
            {
                int index = IndexOf(node.grantsPower);
                if (index >= 0 && !IsUnlocked(index))
                    Unlock(index);
                else
                    Announce(node.nodeName + "!");
                break;
            }

            default: // Slot e Stone: as regras vêm na 4.2b
                Announce(node.nodeName + "!");
                break;
        }
    }

    // falta algum requisito (tier anterior, poderes pais, nós extras, nível do jogador)?
    public bool ArePrerequisitesMet(SkillNode node)
    {
        if (node == null)
            return false;

        // Slot e Stone ficam travados até a 4.2b
        if (node.kind == SkillNode.NodeKind.Slot || node.kind == SkillNode.NodeKind.Stone)
            return false;

        if (node.IsBranchNode)
        {
            // o galho precisa ser de um poder da lista Powers...
            if (IndexOf(node.power) < 0)
                return false;

            // ...e o tier anterior do mesmo galho precisa estar comprado
            if (node.tier > 1 && !purchasedNodes.Contains(PreviousTier(node)))
                return false;
        }

        // fusão: cada poder pai precisa estar no nível pedido
        int minLevel = Mathf.Max(1, node.requiredLevel);
        if (node.requiredPowers != null)
            foreach (PowerData power in node.requiredPowers)
                if (power != null && GetLevel(IndexOf(power)) < minLevel)
                    return false;

        if (node.requiredNodes != null)
            foreach (SkillNode required in node.requiredNodes)
                if (required != null && !purchasedNodes.Contains(required))
                    return false;

        if (node.requiredPlayerLevel > 0 &&
            (!PlayerLevelBridge.IsAvailable || PlayerLevelBridge.Current < node.requiredPlayerLevel))
            return false;

        return true;
    }

    // nó do tier de baixo no mesmo galho (null no tier I, ou se ele falta na árvore)
    public SkillNode PreviousTier(SkillNode node)
    {
        return tree != null && node != null && node.IsBranchNode && node.tier > 1
            ? tree.GetBranchNode(node.power, node.tier - 1)
            : null;
    }

    // fechado por ESCOLHA, não por falta de algo
    private bool IsSealed(SkillNode node)
    {
        // só uma fusão por partida
        if (node.IsFusion)
            return purchasedNodes.Any(n => n.IsFusion);

        if (!node.IsBranchNode)
            return false;

        int owner = IndexOf(node.power);
        if (owner < 0)
            return false;

        // galho não começado e os espaços de poder estão cheios: fecha o galho inteiro
        if (!IsUnlocked(owner) && !HasFreeSlot)
            return true;

        // maestria: se outro galho já chegou nela, este para no tier de baixo
        return node.tier >= masteryTier && HasMasteryElsewhere(owner);
    }

    // algum OUTRO poder já chegou no tier de maestria?
    public bool HasMasteryElsewhere(int powerIndex)
    {
        for (int i = 0; i < levels.Length; i++)
            if (i != powerIndex && !powers[i].fusionOnly && levels[i] >= masteryTier)
                return true;

        return false;
    }

    // nós ligados ao poder: o galho dele e as fusões em que ele é pai
    public IEnumerable<SkillNode> NodesOf(int powerIndex)
    {
        if (!IsValid(powerIndex) || tree == null)
            return Enumerable.Empty<SkillNode>();

        PowerData power = powers[powerIndex];
        return tree.AllNodes.Where(n =>
            (n.IsBranchNode && n.power == power) ||
            (n.IsFusion && n.requiredPowers != null && n.requiredPowers.Contains(power)));
    }

    // posição do poder na lista Powers (-1 se não está nela)
    public int IndexOf(PowerData power)
    {
        return power != null ? Array.IndexOf(powers, power) : -1;
    }

    public bool CanAffordNode(SkillNode node)
    {
        return node != null && CanAfford(node.cost);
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

    // ---------- lançar ----------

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

    // ---------- avisos ----------

    // texto sobre o personagem (aparece quando o livro fecha, porque o tempo está parado)
    private void Announce(string message)
    {
        DamageNumber.SpawnText(transform.position + Vector3.up * 1.4f,
            message, new Color(1f, 0.85f, 0.35f, 1f), 0.8f, 2f);
    }

    private void AnnounceLevel(int index, string suffix)
    {
        Announce(powers[index].powerName + " " + suffix);
    }

    private bool IsValid(int index)
    {
        return levels != null && index >= 0 && index < levels.Length;
    }

    // ---------- testes ----------
    // No Play: clique nos 3 pontinhos do componente PowerManager e escolha a opção.

    [ContextMenu("TESTE: +20 de cada reagente")]
    private void CheatGiveReagents()
    {
        if (inventory == null)
            return;

        foreach (ReagentType type in Enum.GetValues(typeof(ReagentType)))
            inventory.AddReagent(type, 20);
    }

    [ContextMenu("TESTE: comprar os Debug Nodes em ordem")]
    private void CheatBuyDebugNodes()
    {
        if (debugNodes == null || debugNodes.Length == 0)
        {
            Debug.LogWarning("Coloque nós na lista Debug Nodes do PowerManager.");
            return;
        }

        foreach (SkillNode node in debugNodes)
        {
            if (node == null)
                continue;

            NodeStatus before = GetNodeStatus(node);
            bool bought = TryPurchaseNode(node);
            Debug.Log(bought ? $"Comprou '{node.nodeName}'." : $"Não comprou '{node.nodeName}': {before}");
        }
    }

    [ContextMenu("TESTE: listar os nós da árvore")]
    private void CheatListNodes()
    {
        if (tree == null)
        {
            Debug.LogWarning("O PowerManager não tem o asset GrimoireTreeData no campo Tree.");
            return;
        }

        foreach (SkillNode node in tree.AllNodes)
        {
            string where = node.IsBranchNode && node.power != null
                ? $"{node.power.powerName} tier {node.tier}"
                : node.kind.ToString();
            Debug.Log($"{where} | {node.nodeName}: {GetNodeStatus(node)}");
        }

        Debug.Log($"Espaços: {LearnedPowerCount}/{MaxPowers}. Níveis: " +
                  string.Join(", ", powers.Select((p, i) => p.powerName + " " + levels[i])));
    }

    [ContextMenu("TESTE: abrir o espaço extra com Ouro")]
    private void CheatGoldSlot()
    {
        bool opened = TryUnlockGoldSlot();
        Debug.Log(opened
            ? $"Espaço extra aberto. Poderes: {LearnedPowerCount}/{MaxPowers}"
            : $"Não abriu: escolha atual = {extraSlot}, Ouro = {(inventory != null ? inventory.GetQuantity(ReagentType.Gold) : 0)}");
    }
}
using System; 
using System.Collections.Generic;
using UnityEngine;

// precisa adicionar reagentInventory ao gameobject do jogador
// o evento OnInventoryChanged permitirá atualizar a interface de quantidades sem precisar consultar o inventário a cada frame.

public class ReagentInventory : MonoBehaviour {
    private readonly Dictionary<ReagentType, int> reagents = new Dictionary<ReagentType, int>(); 

    public event Action OnInventoryChanged;

    [ContextMenu("Debug Inventory")]
    public void DebugInventory()
    {
        Debug.Log("=== Inventário do Player ===");

        if (reagents.Count == 0)
        {
            Debug.Log("Inventário vazio.");
            return;
        }

        foreach (var reagent in reagents)
        {
            Debug.Log($"{reagent.Key}: {reagent.Value}");
        }
    }

    public int GetQuantity(ReagentType type) {
        return reagents.TryGetValue(type, out int quantity) ? quantity : 0; 
    }

    public void AddReagent(ReagentType type, int quantity) {
        if (quantity <= 0) return;

        if (!reagents.ContainsKey(type)) {
            reagents[type] = 0;
        }
        reagents[type] += quantity;
        OnInventoryChanged?.Invoke();
        Debug.Log($"Added {quantity} of {type}. Total: {reagents[type]}");
    }

    public bool HasReagent(ReagentType type, int quantity) {
        return GetQuantity(type) >= quantity; 
    }

    public bool ConsumeReagent(ReagentType type, int quantity) {
        if (quantity <= 0 || !HasReagent(type, quantity)) return false;
        reagents[type] -= quantity;
        OnInventoryChanged?.Invoke();
        Debug.Log($"Consumed {quantity} of {type}. Remaining: {reagents[type]}");
        return true;
    }
}
using UnityEngine;

// reagente que o jogador pode coletar
public class ReagentPickup : MonoBehaviour {
    [SerializeField] private ReagentType reagentType;
    [SerializeField] private int quantity = 1;

    [Header("Pickup Settings")]
    [SerializeField] private float pickupRadius = 1f;

    private Transform playerTransform;

    private void Start() {
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) {
            playerTransform = playerObject.transform;
        } else {
            Debug.LogWarning("Player object not found in the scene.");
        }
        playerTransform = playerObject.transform;
    }

    public void Initialize(ReagentType type, int amount) {
        reagentType = type;
        quantity = amount;
    }

    private void Update() {
        if (playerTransform == null)
            return;

        float distance = Vector2.Distance(
            transform.position,
            playerTransform.position
        );

        if (distance > pickupRadius)
            return;

        ReagentInventory inventory = playerTransform.GetComponentInChildren<ReagentInventory>();

        if (inventory == null)
            inventory = playerTransform.GetComponentInParent<ReagentInventory>();

        if (inventory == null)
            return;

        inventory.AddReagent(reagentType, quantity);
        Sound.Play("pickup");
        Destroy(gameObject);
    }
}
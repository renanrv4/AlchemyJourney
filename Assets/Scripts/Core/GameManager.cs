using UnityEngine;

public class GameManager : MonoBehaviour {
    public static GameManager Instance { get; private set; }

    [Header("Difficulty Settings")]
    [SerializeField] private float healthIncreasePerMinute = 0.15f;
    [SerializeField] private float maxHealthMultiplier = 5f;
    [SerializeField] private float damageIncreasePerMinute = 0.07f;
    [SerializeField] private float maxDamageMultiplier = 2f;

    public float SurvivalTime { get; private set; }

    private bool isGameOver;

    public bool IsNewRecord { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DropPity.ResetRun(); // partida nova: o azar acumulado dos drops raros começa do zero
    }

    private void Update() {
        if (isGameOver) return;

        SurvivalTime += Time.deltaTime;
    }

    public float GetHealthMultiplier() {
        float elapsedMinutes = SurvivalTime / 60f;

        return Mathf.Min(
            1f + elapsedMinutes * healthIncreasePerMinute,
            maxHealthMultiplier
        );
    }

    // multiplica o dano que os inimigos causam no jogador
    public float GetDamageMultiplier() {
        float elapsedMinutes = SurvivalTime / 60f;

        return Mathf.Min(
            1f + elapsedMinutes * damageIncreasePerMinute,
            maxDamageMultiplier
        );
    }

    public void EndGame() {
        if (isGameOver) return;

        isGameOver = true;
        IsNewRecord = BestTime.Submit(SurvivalTime);
        Debug.Log($"Game Over! Survival time: {SurvivalTime:F1}s");
    }
}

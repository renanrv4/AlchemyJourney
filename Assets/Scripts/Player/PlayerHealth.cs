using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    public float CurrentHealth { get; private set; }

    private bool isDead;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        Debug.Log($"Player health: {CurrentHealth}/{maxHealth}");
        Sound.Play("player_hurt");

        if (CurrentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        isDead = true;
        Sound.StopMusic(2f);
        Sound.Play("game_over");

        if (GameManager.Instance != null)
            GameManager.Instance.EndGame();

        Debug.Log("Player defeated!");
    }
}

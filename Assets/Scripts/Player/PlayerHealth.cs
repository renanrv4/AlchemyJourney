using System;             
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;   

    public event Action<float, float> OnHealthChanged;

    private bool isDead;

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        Debug.Log($"Player health: {CurrentHealth}/{maxHealth}");

        OnHealthChanged?.Invoke(CurrentHealth, maxHealth); 

        if (CurrentHealth <= 0f)
            Die();
    }

    private void Die()
    {
        isDead = true;

        if (GameManager.Instance != null)
            GameManager.Instance.EndGame();

        Debug.Log("Player defeated!");
    }

    [ContextMenu("Teste: tomar 10 de dano")]
    private void TestDamage() => TakeDamage(10f);
}
using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private float maxHealth = 100f;
    [Tooltip("Tempo invulnerável depois de levar dano (evita morrer instantaneamente cercado).")]
    [SerializeField] private float invulnerabilityTime = 1f;

    public float CurrentHealth { get; private set; }
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;

    // avisa a barra de vida / tela de fim de jogo
    public event Action Changed;
    public event Action Died;

    private bool isDead;
    private float invulnerableUntil;
    private float shieldUntil; // Pedra Filosofal: invulnerável sem piscar (a aura dourada mostra)

    public bool IsShielded => !isDead && Time.time < shieldUntil;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        PlayerHUD.Create(this);
    }

    // pisca enquanto está invulnerável
    private void LateUpdate()
    {
        if (spriteRenderer == null)
            return;

        bool blinking = !isDead && Time.time < invulnerableUntil;
        spriteRenderer.enabled = !blinking || Mathf.Repeat(Time.time * 12f, 1f) > 0.35f;
    }

    private void Awake()
    {
        CurrentHealth = maxHealth;

        if (GetComponent<PlayerLevel>() == null)
            gameObject.AddComponent<PlayerLevel>();
    }

    // devolve true se o dano foi aplicado (false se morto ou invulnerável)
    public bool TakeDamage(float amount)
    {
        if (isDead || amount <= 0f || Time.time < invulnerableUntil || IsShielded)
            return false;

        invulnerableUntil = Time.time + invulnerabilityTime;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);

        Debug.Log($"Player health: {CurrentHealth}/{maxHealth}");
        Sound.Play("player_hurt");
        Changed?.Invoke();

        if (CurrentHealth <= 0f)
            Die();

        return true;
    }

    // nenhum dano entra por 'seconds' segundos (todo dano no jogador passa por TakeDamage)
    public void GrantShield(float seconds)
    {
        if (isDead || seconds <= 0f)
            return;

        shieldUntil = Mathf.Max(shieldUntil, Time.time + seconds);
    }

    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        Changed?.Invoke();
    }

    // aumenta a vida máxima (subir de nível); não cura sozinho
    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f)
            return;

        maxHealth += amount;
        Changed?.Invoke();
    }

    private void Die()
    {
        isDead = true;
        Sound.StopMusic(2f);
        Sound.Play("game_over");

        if (GameManager.Instance != null)
            GameManager.Instance.EndGame();

        Debug.Log("Player defeated!");
        Died?.Invoke();
    }
}

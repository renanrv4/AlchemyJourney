
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [Tooltip("Ataque: Espaço, J ou clique esquerdo (segurar ataca de novo assim que puder).")]
    [SerializeField] private float attackCooldown = 0.4f;   // tempo mínimo entre um golpe e outro (conta a partir do início do golpe)
    [SerializeField] private string attackState = "SwordCut";
    [Tooltip("Duração do corte na tela. A animação é acelerada para caber nesse tempo.")]
    [SerializeField] private float attackDuration = 0.25f;
    [Tooltip("Momento do golpe que causa dano (0 = início, 1 = fim do corte).")]
    [SerializeField, Range(0f, 1f)] private float damageMoment = 0.3f;

    [Header("References")]
    [SerializeField] private GameObject attackPivot;
    [SerializeField] private GameObject attackObject;
    [SerializeField] private Animator attackAnimator;
    [SerializeField] private SpriteRenderer attackRenderer;

    [Header("Damage Settings")]
    [SerializeField] private float damage = 30f;
    [SerializeField] private LayerMask enemyLayers;
    [SerializeField] private float knockbackForce = 6f;

    [Header("Mira")]
    [Tooltip("Com o mouse, o golpe vai na direção do cursor. Com teclado, vira para o inimigo mais próximo dentro deste raio (ninguém perto = direção em que está andando).")]
    [SerializeField] private bool autoAim = true;
    [SerializeField] private float autoAimRange = 4f;

    private Collider2D attackCollider;
    private readonly List<Collider2D> hitTargets = new List<Collider2D>();

    private float cooldownTimer;
    private float clipLength = 1f;
    private bool isAttacking;
    private Vector2 aimDirection = Vector2.right;
    private Vector3 rightPosition;

    private PlayerAim aim;
    private PlayerLevel level;

    private void Awake()
    {
        aim = GetComponent<PlayerAim>();
        if (aim == null)
            aim = gameObject.AddComponent<PlayerAim>();
    }
    private void Start()
    {
        rightPosition = attackPivot.transform.localPosition;
        level = GetComponent<PlayerLevel>();

        attackObject.SetActive(false);

        // duração real da animação, para acelerar até caber em attackDuration
        if (attackAnimator != null && attackAnimator.runtimeAnimatorController != null)
            foreach (AnimationClip clip in attackAnimator.runtimeAnimatorController.animationClips)
                if (clip.name == attackState)
                    clipLength = clip.length;

        attackCollider = attackObject.GetComponent<Collider2D>();

        if (attackCollider == null)
            Debug.LogError("AttackObject needs a Collider2D component.");

        UpdateAttackDirection();
    }

    // compatibilidade: so esquerda/direita
    public void SetFacingDirection(float direction)
    {
        if (Mathf.Approximately(direction, 0f)) return;
        SetAimDirection(new Vector2(direction, 0f));
    }

    // para onde o ataque aponta: qualquer direcao (cima, baixo, diagonais...)
    public void SetAimDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f) return;

        direction.Normalize();
        aim.SetMovementDirection(direction);

        // durante o golpe a mira fica travada no alvo
        if (isAttacking) return;
        if ((direction - aimDirection).sqrMagnitude < 0.0001f) return;

        aimDirection = direction;
        UpdateAttackDirection();
    }

    private void UpdateAttackDirection()
    {
        // o sprite do corte aponta para a direita; para a esquerda ele e espelhado
        // (assim nunca fica de cabeca para baixo) e girado ate a direcao desejada
        float reach = Mathf.Abs(rightPosition.x);
        attackPivot.transform.localPosition = new Vector3(
            aimDirection.x * reach,
            aimDirection.y * reach + rightPosition.y,
            rightPosition.z
        );

        bool left = aimDirection.x < -0.1f;
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
        if (left) angle -= 180f;

        attackPivot.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        attackRenderer.flipX = left;
    }

    private void Update()
    {
        cooldownTimer -= Time.deltaTime;

        // jogo pausado, livro aberto ou fim de jogo: não ataca
        if (Time.timeScale <= 0f || PauseMenu.IsPaused || isAttacking || cooldownTimer > 0f)
            return;

        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        bool keyAttack = kb != null && (kb.spaceKey.isPressed || kb.jKey.isPressed);
        // clique em cima de um botão da interface não é ataque
        bool mouseAttack = mouse != null && mouse.leftButton.isPressed &&
            (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());

        if (mouseAttack)
             StartAttack(aim.CursorDirection());
        else if (keyAttack)
            StartAttack(autoAim ? aim.GetAutoAimDirection(autoAimRange) : aim.MovementDirection);
    }

    private void StartAttack(Vector2 direction)
    {
        isAttacking = true;
        cooldownTimer = attackCooldown;

        aimDirection = direction;
        UpdateAttackDirection();

        attackObject.SetActive(true);
        attackAnimator.speed = clipLength / Mathf.Max(0.05f, attackDuration);
        attackAnimator.Play(attackState, 0, 0f);
        Sound.Play("sword");
        StartCoroutine(AttackRoutine());
    }

    private IEnumerator AttackRoutine()
    {
        // Aguarda o momento do impacto
        float damageDelay = attackDuration * damageMoment;
        yield return new WaitForSeconds(damageDelay);

        DealDamage();

        // Aguarda o restante da animação
        yield return new WaitForSeconds(
            Mathf.Max(0f, attackDuration - damageDelay)
        );

        attackObject.SetActive(false);
        isAttacking = false;

        aimDirection = aim.MovementDirection;
        UpdateAttackDirection();
    }

    public void DealDamage()
    {
        if (attackCollider == null) {
            return;
        }

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayers);
        filter.useTriggers = true;

        hitTargets.Clear();

        attackCollider.Overlap(filter, hitTargets);
        float hitDamage = damage * (level != null ? level.DamageMultiplier : 1f);
        foreach (Collider2D target in hitTargets)
        {
            Enemy enemy = target.GetComponentInParent<Enemy>();

            if (enemy == null)
                continue;

            enemy.TakeDamage(hitDamage);
            enemy.Knockback((Vector2)enemy.transform.position - (Vector2)transform.position, knockbackForce);
        }
    }

    public bool IsAttacking => isAttacking;
    public Vector2 AttackDirection => aimDirection;
}

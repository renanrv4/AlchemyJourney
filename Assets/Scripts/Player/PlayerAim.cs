using UnityEngine;
using UnityEngine.InputSystem;

// Mira compartilhada entre a espada e os poderes. Fica no Player.
// Teclado e poderes: inimigo mais próximo > direção do movimento.
// O cursor só é usado pelo clique da espada.
public class PlayerAim : MonoBehaviour
{
    public Vector2 MovementDirection { get; private set; } = Vector2.right;

    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
    }

    public void SetMovementDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.01f)
            return;

        MovementDirection = direction.normalized;
    }

    // ---------- mouse (só o clique da espada) ----------

    public Vector2 CursorDirection()
    {
        if (cam == null || Mouse.current == null)
            return MovementDirection;

        Vector2 screen = Mouse.current.position.ReadValue();
        Vector2 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
        Vector2 direction = world - (Vector2)transform.position;
        return direction.sqrMagnitude > 0.01f ? direction.normalized : MovementDirection;
    }

    // ---------- mira automática ----------

    public bool TryFindNearestEnemy(float range, out Enemy nearest)
    {
        nearest = null;
        float best = range * range;
        Vector2 origin = transform.position;

        foreach (Enemy enemy in Enemy.Active)
        {
            if (enemy == null || enemy.IsDead)
                continue;

            float sqr = ((Vector2)enemy.transform.position - origin).sqrMagnitude;

            if (sqr < best && sqr > 0.0001f)
            {
                best = sqr;
                nearest = enemy;
            }
        }

        return nearest != null;
    }

    // direção: inimigo mais próximo dentro de 'range' > movimento
    public Vector2 GetAutoAimDirection(float range)
    {
        if (TryFindNearestEnemy(range, out Enemy enemy))
            return ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;

        return MovementDirection;
    }

    // ponto no chão: inimigo mais próximo dentro de 'range' > à frente do movimento
    public Vector2 GetAutoAimPoint(float range)
    {
        if (TryFindNearestEnemy(range, out Enemy enemy))
            return enemy.transform.position;

        return (Vector2)transform.position + MovementDirection * range;
    }
}
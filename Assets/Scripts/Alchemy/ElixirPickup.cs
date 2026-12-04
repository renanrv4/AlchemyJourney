using UnityEngine;

// Elixir: frasco de cura que às vezes cai dos inimigos.
// Com vida cheia ele fica no chão esperando (não é desperdiçado); ferido, o ímã puxa até você.
// Visual feito por código, não precisa de prefab: ElixirPickup.Spawn(posição).
public class ElixirPickup : MonoBehaviour
{
    private const float HealAmount = 15f;
    private const float MagnetRadius = 3f;
    private const float PickupRadius = 0.5f;
    private const float Lifetime = 30f;

    private static Sprite flaskSprite;

    private Transform player;
    private PlayerHealth health;
    private SpriteRenderer spriteRenderer;
    private bool attracted;
    private float speed;
    private float age;
    private Vector3 baseScale;

    public static void Spawn(Vector3 position)
    {
        GameObject go = new GameObject("Elixir");
        go.transform.position = position + (Vector3)(Random.insideUnitCircle * 0.3f);
        go.AddComponent<ElixirPickup>();
    }

    private void Start()
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = GetFlaskSprite();
        spriteRenderer.sortingLayerName = "Default";
        spriteRenderer.sortingOrder = 5;
        baseScale = Vector3.one * 0.55f;
        transform.localScale = baseScale;

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
        {
            player = playerObject.transform;
            health = playerObject.GetComponent<PlayerHealth>();
        }
    }

    private void Update()
    {
        age += Time.deltaTime;

        // pisca nos últimos 5s antes de sumir
        float remaining = Lifetime - age;
        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float bob = Mathf.Sin(age * 4f) * 0.5f + 0.5f;
        transform.localScale = baseScale * (1f + 0.1f * bob);
        spriteRenderer.enabled = remaining > 5f || Mathf.Repeat(age * 8f, 1f) > 0.3f;

        if (player == null || health == null || health.IsDead)
            return;

        bool hurt = health.CurrentHealth < health.MaxHealth;
        Vector2 toPlayer = (Vector2)player.position - (Vector2)transform.position;
        float distance = toPlayer.magnitude;

        if (!hurt)
        {
            attracted = false;
            return;
        }

        if (!attracted && distance <= MagnetRadius)
        {
            attracted = true;
            speed = 4f;
        }

        if (attracted && distance > PickupRadius)
        {
            speed += 25f * Time.deltaTime;
            float step = Mathf.Min(distance, speed * Time.deltaTime);
            transform.position += (Vector3)(toPlayer / distance * step);
            distance -= step;
        }

        if (distance <= PickupRadius)
        {
            health.Heal(HealAmount);
            Sound.Play("ready");
            DamageNumber.SpawnHeal(transform.position + Vector3.up * 0.5f, HealAmount);
            Destroy(gameObject);
        }
    }

    // frasco vermelho redondo com gargalo e brilho
    private static Sprite GetFlaskSprite()
    {
        if (flaskSprite != null)
            return flaskSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color glass = new Color(0.25f, 0.12f, 0.12f, 1f);
        Color liquid = new Color(0.9f, 0.15f, 0.3f, 1f);
        Color shine = new Color(1f, 0.85f, 0.9f, 1f);
        Color cork = new Color(0.6f, 0.4f, 0.2f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color c = clear;
                float dx = x - 15.5f;
                float dy = y - 11f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d <= 10f) c = d > 8.6f ? glass : liquid;                      // bojo
                else if (y >= 19 && y <= 25 && Mathf.Abs(dx) <= 3f)                 // gargalo
                    c = Mathf.Abs(dx) > 2f ? glass : new Color(1f, 1f, 1f, 0.35f);
                if (y >= 26 && y <= 29 && Mathf.Abs(dx) <= 3.5f) c = cork;          // rolha
                if (d <= 8.6f && dx > -6f && dx < -3f && dy > 1f && dy < 6f) c = shine; // brilho

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        flaskSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.4f), 32f);
        return flaskSprite;
    }
}

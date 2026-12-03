using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Barras de vida e de nível do jogador (canto superior esquerdo) + tela de fim de jogo.
// Criado sozinho pelo PlayerHealth, não precisa colocar na cena.
public class PlayerHUD : MonoBehaviour
{
    private const float BarWidth = 300f;
    private const float BarHeight = 30f;

    private const float XpBarHeight = 28f;
    private const float BadgeWidth = 72f;
    private const float BadgeHeight = 66f;
    private const float BarX = 24f + BadgeWidth + 8f; // barras ao lado do selo

    private PlayerHealth health;
    private PlayerLevel level;
    private RectTransform xpFill;
    private Text levelNumber;
    private Text xpLabel;
    private RectTransform levelBadge;
    private int shownLevel = 1;
    private RectTransform fill;
    private Image fillImage;
    private Text label;
    private GameObject hudRoot;
    private GameObject gameOverRoot;
    private Text gameOverTime;
    private Text gameOverRecord;
    private Button retryButton;
    private float shownRatio = 1f;

    public static void Create(PlayerHealth health)
    {
        GameObject go = new GameObject("PlayerHUD");
        PlayerHUD hud = go.AddComponent<PlayerHUD>();
        hud.health = health;
    }

    private void Start()
    {
        UIKit.EnsureEventSystem();

        Canvas hud = UIKit.NewCanvas("PlayerHudCanvas", transform, 390);
        hudRoot = hud.gameObject;
        BuildHealthBar(hud.transform);
        BuildXpBar(hud.transform);
        BuildLevelBadge(hud.transform);

        Canvas over = UIKit.NewCanvas("GameOverCanvas", transform, 600);
        BuildGameOver(over.transform);
        gameOverRoot.SetActive(false);

        if (health != null)
        {
            health.Changed += Refresh;
            health.Died += OnDied;
            level = health.GetComponent<PlayerLevel>();
        }

        if (level != null)
            level.Changed += RefreshLevel;

        Refresh();
        RefreshLevel();
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.Changed -= Refresh;
            health.Died -= OnDied;
        }

        if (level != null)
            level.Changed -= RefreshLevel;
    }

    private void Update()
    {
        // esconde junto com o resto do HUD quando o jogo está pausado / livro aberto
        if (hudRoot != null && !gameOverRoot.activeSelf)
        {
            hudRoot.SetActive(Time.timeScale > 0f);
        }

        // o selo "salta" quando o nível sobe e volta ao tamanho normal
        if (levelBadge != null)
            levelBadge.localScale = Vector3.MoveTowards(levelBadge.localScale, Vector3.one, Time.unscaledDeltaTime);

        if (health == null || fill == null)
        {
            return;
        }

        // a barra desce suave em vez de pular
        float target = health.CurrentHealth / Mathf.Max(1f, health.MaxHealth);
        shownRatio = Mathf.MoveTowards(shownRatio, target, Time.unscaledDeltaTime * 1.5f);
        fill.anchorMax = new Vector2(shownRatio, 1f);
        fillImage.color = Color.Lerp(new Color(0.85f, 0.15f, 0.15f), new Color(0.35f, 0.8f, 0.3f), Mathf.InverseLerp(0.25f, 0.75f, shownRatio));
    }

    private void Refresh()
    {
        if (health == null || label == null)
        {
            return;
        }

        label.text = "Vida  " + Mathf.CeilToInt(health.CurrentHealth) + " / " + Mathf.CeilToInt(health.MaxHealth);
    }

    private void BuildHealthBar(Transform parent)
    {
        RectTransform frame = UIKit.NewRect("HealthBar", parent);
        frame.anchorMin = frame.anchorMax = new Vector2(0f, 1f);
        frame.pivot = new Vector2(0f, 1f);
        frame.anchoredPosition = new Vector2(BarX, -104f);
        frame.sizeDelta = new Vector2(BarWidth, BarHeight);
        Image back = frame.gameObject.AddComponent<Image>();
        back.color = new Color(0.09f, 0.06f, 0.05f, 0.92f);
        back.raycastTarget = false;

        fill = UIKit.NewRect("Fill", frame);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(4f, 4f);
        fill.offsetMax = new Vector2(-4f, -4f);
        fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.raycastTarget = false;

        label = UIKit.Label(frame, "", false, 24, TextAnchor.MiddleCenter, UIKit.Paper, Vector2.zero, new Vector2(BarWidth, BarHeight));
        UIKit.Stretch(label.rectTransform);
    }

    private void RefreshLevel()
    {
        if (level == null || levelNumber == null)
            return;

        float ratio = level.IsMaxLevel ? 1f : Mathf.Clamp01((float)level.Xp / level.XpToNextLevel);
        xpFill.anchorMax = new Vector2(ratio, 1f);
        levelNumber.text = level.Level.ToString();
        xpLabel.text = level.IsMaxLevel ? "Nível máximo" : "XP  " + level.Xp + " / " + level.XpToNextLevel;

        if (level.Level > shownLevel)
            levelBadge.localScale = Vector3.one * 1.45f;
        shownLevel = level.Level;
    }

    // selo grande com o número do nível, à esquerda das barras
    private void BuildLevelBadge(Transform parent)
    {
        levelBadge = UIKit.NewRect("LevelBadge", parent);
        levelBadge.anchorMin = levelBadge.anchorMax = new Vector2(0f, 1f);
        levelBadge.pivot = new Vector2(0.5f, 0.5f); // cresce a partir do centro
        levelBadge.anchoredPosition = new Vector2(24f + BadgeWidth * 0.5f, -104f - BadgeHeight * 0.5f);
        levelBadge.sizeDelta = new Vector2(BadgeWidth, BadgeHeight);
        Image border = levelBadge.gameObject.AddComponent<Image>();
        border.color = UIKit.Gold;
        border.raycastTarget = false;

        RectTransform inner = UIKit.NewRect("Inner", levelBadge);
        UIKit.Stretch(inner);
        inner.offsetMin = new Vector2(4f, 4f);
        inner.offsetMax = new Vector2(-4f, -4f);
        Image back = inner.gameObject.AddComponent<Image>();
        back.color = new Color(0.09f, 0.06f, 0.05f, 1f);
        back.raycastTarget = false;

        UIKit.Label(levelBadge, "NÍVEL", false, 18, TextAnchor.MiddleCenter, UIKit.Paper, new Vector2(0f, 18f), new Vector2(BadgeWidth, 22f));
        levelNumber = UIKit.Label(levelBadge, "1", true, 40, TextAnchor.MiddleCenter, UIKit.GoldLight, new Vector2(0f, -10f), new Vector2(BadgeWidth, 42f));
    }

    // barra de XP logo abaixo da barra de vida
    private void BuildXpBar(Transform parent)
    {
        RectTransform frame = UIKit.NewRect("XpBar", parent);
        frame.anchorMin = frame.anchorMax = new Vector2(0f, 1f);
        frame.pivot = new Vector2(0f, 1f);
        frame.anchoredPosition = new Vector2(BarX, -142f);
        frame.sizeDelta = new Vector2(BarWidth, XpBarHeight);
        Image back = frame.gameObject.AddComponent<Image>();
        back.color = new Color(0.09f, 0.06f, 0.05f, 0.92f);
        back.raycastTarget = false;

        RectTransform area = UIKit.NewRect("Area", frame);
        UIKit.Stretch(area);
        area.offsetMin = new Vector2(3f, 3f);
        area.offsetMax = new Vector2(-3f, -3f);

        xpFill = UIKit.NewRect("Fill", area);
        UIKit.Stretch(xpFill);
        Image xpImage = xpFill.gameObject.AddComponent<Image>();
        xpImage.color = new Color(0.55f, 0.4f, 0.85f);
        xpImage.raycastTarget = false;

        xpLabel = UIKit.Label(frame, "", false, 20, TextAnchor.MiddleCenter, UIKit.Paper, Vector2.zero, new Vector2(BarWidth, XpBarHeight));
        UIKit.Stretch(xpLabel.rectTransform);
    }

    private void BuildGameOver(Transform parent)
{
    RectTransform panel = UIKit.NewPanel(
        "GameOver",
        parent,
        new Vector2(760f, 640f),
        out gameOverRoot
    );

    UIKit.Label(panel, "Fim da jornada", true, 90,
        TextAnchor.MiddleCenter, UIKit.GoldLight,
        new Vector2(0f, 200f), new Vector2(700f, 120f));

    UIKit.Label(panel, "a obra se desfez... mas pode recomeçar", false, 36,
        TextAnchor.MiddleCenter, UIKit.Paper,
        new Vector2(0f, 120f), new Vector2(700f, 60f),
        FontStyle.Italic);

    gameOverTime = UIKit.Label(panel, "", false, 42, TextAnchor.MiddleCenter, UIKit.Paper, new Vector2(0f, 40f), new Vector2(700f, 60f));
    gameOverRecord = UIKit.Label(panel, "", false, 34, TextAnchor.MiddleCenter, UIKit.Paper, new Vector2(0f, -10f), new Vector2(700f, 50f));

    retryButton = UIKit.MakeButton(panel, "Tentar de novo", new Vector2(0f, -110f), Retry);
    
    UIKit.MakeButton(panel, "Menu inicial", new Vector2(0f, -220f), BackToMenu);

}

    private void OnDied()
    {
        Refresh();
        Invoke(nameof(ShowGameOver), 1.2f); // deixa ver o golpe final antes de congelar
    }

    
    private void ShowGameOver()
    {
       float time = GameManager.Instance != null ? GameManager.Instance.SurvivalTime : 0f;
       gameOverTime.text = "Sobreviveu " + BestTime.Format(time) +
            (level != null ? "  •  Nível " + level.Level : "");

        bool isNew = GameManager.Instance != null && GameManager.Instance.IsNewRecord;
        gameOverRecord.text = isNew ? "Novo recorde!" : "Recorde: " + BestTime.Format(BestTime.Value);
        gameOverRecord.color = isNew ? UIKit.GoldLight : UIKit.Paper;
    
        Time.timeScale = 0f;
        hudRoot.SetActive(false);
        gameOverRoot.SetActive(true);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
        }
    }


    private void Retry()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BackToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(Sound.MenuScene);
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu de pausa (Esc) com configurações. Criado automaticamente em toda cena de jogo
// pelo sistema de som, então não precisa ser colocado na cena.
public class PauseMenu : MonoBehaviour
{
    private const string KeyFullscreen = "menu_fullscreen";

    private GameObject hudRoot;
    private GameObject pauseRoot;
    private GameObject settingsRoot;
    private Button resumeButton;
    private Button settingsBackButton;
    private Text fullscreenLabel;

    private bool paused;
    public static bool IsPaused { get; private set; }
    private bool bookWasOpenLastFrame;
    private float previousTimeScale = 1f;

    public static void CreateFor(Scene scene)
    {
        if (FindAnyObjectByType<PauseMenu>() != null) return;

        GameObject go = new GameObject("PauseMenu");
        SceneManager.MoveGameObjectToScene(go, scene);
        go.AddComponent<PauseMenu>();
    }

    private void Start()
    {
        UIKit.EnsureEventSystem();

        BuildHud();

        Canvas canvas = UIKit.NewCanvas("PauseCanvas", transform, 500);
        BuildPause(canvas.transform);
        BuildSettings(canvas.transform);

        pauseRoot.SetActive(false);
        settingsRoot.SetActive(false);
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (paused)
            {
                if (settingsRoot.activeSelf) ShowPause();
                else Resume();
            }
            // se o livro de poderes estava aberto, o Esc é dele (fecha o livro), não da pausa
            else if (!bookWasOpenLastFrame && Time.timeScale > 0f)
            {
                Pause();
            }
        }

        // o botao do HUD some quando o jogo esta pausado ou com o livro aberto
        if (hudRoot != null) hudRoot.SetActive(!paused && Time.timeScale > 0f);

        // Livro aberto = jogo parado (timeScale 0) sem ser pela pausa.
        // Guardamos isso para o próximo quadro, porque o livro fecha no mesmo Esc.
        bookWasOpenLastFrame = !paused && Time.timeScale == 0f;

        // se o mouse tirou a seleção do botão, o teclado/controle volta a funcionar
        if (paused && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && kb != null &&
            (kb.downArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame))
        {
            Button first = settingsRoot.activeSelf ? settingsBackButton : resumeButton;
            EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    private void OnDestroy()
    {
        IsPaused = false;
        if (paused) Time.timeScale = previousTimeScale;
    }

    // ---------- estados ----------
    private void Pause()
    {
        paused = true;
        IsPaused = true;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Sound.Play("book_open", 0.7f);
        ShowPause();
    }

    private void Resume()
    {
        paused = false;
        IsPaused = false;
        Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        pauseRoot.SetActive(false);
        settingsRoot.SetActive(false);
        Sound.Play("book_close", 0.6f);
        PlayerPrefs.Save();
    }

    private void ShowPause()
    {
        settingsRoot.SetActive(false);
        pauseRoot.SetActive(true);
        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    private void ShowSettings()
    {
        pauseRoot.SetActive(false);
        settingsRoot.SetActive(true);
        EventSystem.current.SetSelectedGameObject(settingsBackButton.gameObject);
    }

    private void BackToMenu()
    {
        Time.timeScale = 1f;
        paused = false;
        IsPaused = false;
        PlayerPrefs.Save();
        SceneManager.LoadScene(Sound.MenuScene);
    }

    private void QuitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---------- construção ----------
    // botao pequeno no canto superior esquerdo: abre o menu de pausa (o mesmo do Esc)
    private void BuildHud()
    {
        Canvas hud = UIKit.NewCanvas("PauseHud", transform, 400);
        hudRoot = hud.gameObject;

        Button b = UIKit.MakeButton(hud.transform, "Menu [Esc]", Vector2.zero, OpenFromButton, new Vector2(200f, 64f), 30);
        RectTransform rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(24f, -24f);

        // o botao nao deve ficar "selecionado" depois do clique (senão o Enter/espaco o reativam)
        b.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private void OpenFromButton()
    {
        if (!paused && Time.timeScale > 0f)
            Pause();
    }

    private void BuildPause(Transform parent)
    {
        RectTransform panel = UIKit.NewPanel("Pause", parent, new Vector2(760f, 760f), out pauseRoot);

        UIKit.Label(panel, "Pausado", true, 96, TextAnchor.MiddleCenter, UIKit.GoldLight, new Vector2(0f, 270f), new Vector2(700f, 120f));
        UIKit.Label(panel, "o tempo parou... por enquanto", false, 40, TextAnchor.MiddleCenter, UIKit.Paper, new Vector2(0f, 190f), new Vector2(700f, 60f), FontStyle.Italic);

        resumeButton = UIKit.MakeButton(panel, "Continuar", new Vector2(0f, 60f), Resume);
        UIKit.MakeButton(panel, "Configurações", new Vector2(0f, -50f), ShowSettings);
        UIKit.MakeButton(panel, "Menu inicial", new Vector2(0f, -160f), BackToMenu);
        UIKit.MakeButton(panel, "Sair", new Vector2(0f, -270f), QuitGame);

        UIKit.Label(panel, "Esc para continuar", false, 30, TextAnchor.MiddleCenter, new Color(UIKit.Paper.r, UIKit.Paper.g, UIKit.Paper.b, 0.6f), new Vector2(0f, -340f), new Vector2(600f, 40f));
    }

    private void BuildSettings(Transform parent)
    {
        RectTransform panel = UIKit.NewPanel("PauseSettings", parent, new Vector2(1060f, 780f), out settingsRoot);

        UIKit.Label(panel, "Configurações", true, 84, TextAnchor.MiddleCenter, UIKit.GoldLight, new Vector2(0f, 290f), new Vector2(900f, 110f));

        UIKit.SliderRow(panel, "Volume geral", 150f, Sound.KeyMaster, 1f, v => Sound.ApplyVolumes());
        UIKit.SliderRow(panel, "Música", 40f, Sound.KeyMusic, 0.8f, v => Sound.ApplyVolumes());
        UIKit.SliderRow(panel, "Efeitos sonoros", -70f, Sound.KeySfx, 0.8f, v => Sound.ApplyVolumes());

        Button fs = UIKit.MakeButton(panel, "", new Vector2(0f, -190f), ToggleFullscreen);
        fullscreenLabel = fs.GetComponentInChildren<Text>();
        RefreshFullscreenLabel();

        settingsBackButton = UIKit.MakeButton(panel, "Voltar", new Vector2(0f, -300f), ShowPause);
    }

    private void ToggleFullscreen()
    {
        bool on = !Screen.fullScreen;
        Screen.fullScreen = on;
        PlayerPrefs.SetInt(KeyFullscreen, on ? 1 : 0);
        RefreshFullscreenLabel(on);
    }

    private void RefreshFullscreenLabel() => RefreshFullscreenLabel(Screen.fullScreen);

    private void RefreshFullscreenLabel(bool on)
    {
        if (fullscreenLabel != null)
            fullscreenLabel.text = on ? "Tela cheia: sim" : "Tela cheia: não";
    }
}

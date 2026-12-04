#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

// Faz o botão Play do Editor sempre começar pela tela inicial,
// independente de qual cena está aberta. Desligue em Tools > Play From Main Menu.
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string PrefKey = "AlchemyJourney.PlayFromMainMenu";
    private const string MenuPath = "Tools/Play From Main Menu";

    private const string GameScenePath = "Assets/Scenes/SampleScene.unity";

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.delayCall += OpenGameSceneIfUntitled;
    }

    // projeto recém-clonado abre numa cena vazia "Untitled": troca pela cena do jogo
    private static void OpenGameSceneIfUntitled()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var active = EditorSceneManager.GetActiveScene();

        if (!string.IsNullOrEmpty(active.path) || EditorSceneManager.sceneCount > 1)
            return;

        // cena vazia tem só a câmera padrão; se alguém montou algo nela, não descarta
        if (active.rootCount > 2)
            return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(GameScenePath) != null)
            EditorSceneManager.OpenScene(GameScenePath);
    }

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled
            ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)
            : null;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
#endif

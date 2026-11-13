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

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += Apply;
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

using UnityEngine;

// Recorde de sobrevivência, salvo em PlayerPrefs.
// Só é atualizado pela morte do jogador (GameManager.EndGame).
public static class BestTime
{
    private const string Key = "best_survival_time";

    public static bool HasRecord => PlayerPrefs.HasKey(Key);
    public static float Value => PlayerPrefs.GetFloat(Key, 0f);

    // true se o tempo bateu o recorde (ou se é o primeiro)
    public static bool Submit(float time)
    {
        if (HasRecord && time <= Value)
            return false;

        PlayerPrefs.SetFloat(Key, time);
        PlayerPrefs.Save();
        return true;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static string Format(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        return minutes + ":" + seconds.ToString("00");
    }
}